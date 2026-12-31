using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OpenTown
{
    public enum NetRole { Solo, Host, Client }

    /// What a player is holding to play with, which decides how hints are worded.
    public enum Device : byte { Keys, Pad, Touch }

    /// Reading and writing the shapes the game sends, so both ends agree on the order.
    public static class Wire
    {
        public static void Put(this BinaryWriter writer, Vector3 value)
        {
            writer.Write(value.x);
            writer.Write(value.y);
            writer.Write(value.z);
        }

        public static void Put(this BinaryWriter writer, Quaternion value)
        {
            writer.Write(value.x);
            writer.Write(value.y);
            writer.Write(value.z);
            writer.Write(value.w);
        }

        /// A string that may be null.
        public static void Text(this BinaryWriter writer, string value)
        {
            writer.Write(value != null);
            if (value != null) writer.Write(value);
        }

        public static Vector3 Point(this BinaryReader reader) => new(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
        public static Quaternion Turn(this BinaryReader reader) => new(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
        public static string Text(this BinaryReader reader) => reader.ReadBoolean() ? reader.ReadString() : null;
    }

    /// The beat at which a copy is told where to be. Between tellings it moves steadily from where it is to
    /// the new place, at the pace tellings have been coming, and waits there if the next is late.
    public struct Beat
    {
        float at, every, wobble;

        public void Mark() => Mark(Time.unscaledTime);

        /// Over the internet tellings come late, early and in pairs. The pace follows their average, with room
        /// for how uneven they are, so one odd gap doesn't speed a copy up or slow it down.
        public void Mark(float now)
        {
            var gap = Mathf.Clamp(now - at, 0.02f, 0.5f);
            if (every <= 0) (every, wobble) = (0.05f, 0);
            else (wobble, every) = (Mathf.Lerp(wobble, Mathf.Abs(gap - every), 0.2f), Mathf.Lerp(every, gap, 0.15f));
            at = now;
        }

        public float Along => Reach(Time.unscaledTime);

        /// How far from the last place to the new one, never past it: a copy that ran on ahead would be pulled
        /// back by the next telling, and be seen to shake.
        public float Reach(float now) => Mathf.Clamp01((now - at) / Mathf.Clamp(every + wobble * 2, 0.04f, 0.4f));
    }

    /// One connection: whole messages in and out over TCP, never blocking the game for long.
    public class Link
    {
        const int Largest = 4 << 20;
        /// The longest message this end will take. A host sets it low: nothing a device sends is big.
        public int Limit = Largest;

        public bool Alive { get; private set; } = true;

        readonly TcpClient socket;
        readonly NetworkStream plain;
        readonly Stream stream;
        byte[] inbox = new byte[1 << 16];
        int filled;
        // Under encryption the socket can't say what is waiting, so one read is always left pending.
        readonly byte[] chunk;
        System.Threading.Tasks.Task<int> reading;

        /// A connection, optionally wrapped in an encrypted stream that has already shaken hands.
        public Link(TcpClient socket, Stream secure = null)
        {
            this.socket = socket;
            (socket.NoDelay, socket.SendTimeout) = (true, 250);
            plain = socket.GetStream();
            stream = secure ?? plain;
            if (secure != null) chunk = new byte[1 << 15];
        }

        /// Sends one message: its length, its kind, then whatever write puts after.
        /// True when the other end is taking what is sent. A state update is skipped when it isn't, since
        /// writing to a full socket would hold up the whole game.
        public bool Ready => Alive && socket.Client.Poll(0, SelectMode.SelectWrite);

        public void Send(byte kind, Action<BinaryWriter> write = null)
        {
            if (!Alive) return;
            using var memory = new MemoryStream();
            using var writer = new BinaryWriter(memory);
            writer.Write(0);
            writer.Write(kind);
            write?.Invoke(writer);
            writer.Flush();
            var bytes = memory.ToArray();
            BitConverter.GetBytes(bytes.Length - 4).CopyTo(bytes, 0);
            try
            {
                stream.Write(bytes, 0, bytes.Length);
            }
            catch (Exception problem) when (problem is IOException or SocketException or ObjectDisposedException)
            {
                Debug.Log($"Link lost while sending: {problem.Message}");
                Alive = false;
            }
        }

        /// Every whole message that has arrived since the last call.
        public List<(byte kind, BinaryReader reader)> Receive()
        {
            var messages = new List<(byte, BinaryReader)>();
            // Only so much is taken in at a time, so a sender faster than this reader can't make it buffer without end.
            var budget = 1 << 20;
            void Grow(int room)
            {
                if (filled + room > Limit + (1 << 16)) Alive = false;
                while (Alive && filled + room > inbox.Length) Array.Resize(ref inbox, inbox.Length * 2);
            }
            try
            {
                while (Alive && chunk != null && budget > 0)
                {
                    reading ??= stream.ReadAsync(chunk, 0, chunk.Length);
                    if (!reading.IsCompleted) break;
                    var read = reading.IsFaulted || reading.IsCanceled ? 0 : reading.Result;
                    reading = null;
                    // Nothing read is how a closed connection shows itself.
                    if (read <= 0) Alive = false;
                    Grow(Mathf.Max(0, read));
                    if (!Alive) break;
                    Buffer.BlockCopy(chunk, 0, inbox, filled, read);
                    filled += read;
                    budget -= read;
                }
                // Readable with nothing to read is how a closed connection shows itself.
                if (chunk == null && socket.Client.Poll(0, SelectMode.SelectRead) && socket.Available == 0) Alive = false;
                while (Alive && chunk == null && budget > 0 && plain.DataAvailable)
                {
                    if (filled == inbox.Length) Grow(1);
                    if (!Alive) break;
                    var got = plain.Read(inbox, filled, inbox.Length - filled);
                    if (got <= 0) Alive = false;
                    filled += Mathf.Max(0, got);
                    budget -= Mathf.Max(0, got);
                }
            }
            catch (Exception problem) when (problem is IOException or SocketException or ObjectDisposedException)
            {
                Debug.Log($"Link lost while receiving: {problem.Message}");
                Alive = false;
            }

            var at = 0;
            while (filled - at >= 4)
            {
                var length = BitConverter.ToInt32(inbox, at);
                if (length < 1 || length > Limit)
                {
                    Alive = false;
                    break;
                }
                if (filled - at - 4 < length) break;
                var body = new byte[length - 1];
                Buffer.BlockCopy(inbox, at + 5, body, 0, body.Length);
                messages.Add((inbox[at + 4], new BinaryReader(new MemoryStream(body))));
                at += 4 + length;
            }
            Buffer.BlockCopy(inbox, at, inbox, 0, filled - at);
            filled -= at;
            return messages;
        }

        public void Close()
        {
            Alive = false;
            socket.Close();
        }
    }

    /// Someone playing on another device, as the host sees them.
    public class Peer
    {
        public Link Link;
        public Player Player;
        public Device Device;
        public string Saved;
        /// When anything last arrived from this device.
        public float Heard = Time.unscaledTime;
        Controls latched;

        /// Takes in the newest input. Presses are kept until the player has acted on them.
        public void Latch(Controls input)
        {
            var kept = latched;
            latched = input;
            latched.Swipe += kept.Swipe;
            latched.Wind = Mathf.Min(latched.Wind + kept.Wind, Player.MostWound);
            latched.Interact |= kept.Interact;
            latched.Map |= kept.Map;
            latched.Next |= kept.Next;
            latched.Previous |= kept.Previous;
            latched.UseLeft |= kept.UseLeft;
            latched.UseRight |= kept.UseRight;
            latched.Inventory |= kept.Inventory;
            latched.Click |= kept.Click;
            latched.AltClick |= kept.AltClick;
            latched.RowTap ??= kept.RowTap;
        }

        /// Lets go of the controls for a device that has stopped sending, so its player doesn't run on.
        public void Still() => (latched.Move, latched.Look, latched.Throttle, latched.Jump, latched.Descend) = (default, default, 0, false, false);

        /// The input for this frame; anything that counts once is then forgotten.
        public Controls Take()
        {
            var input = latched;
            latched = new Controls { Move = input.Move, Look = input.Look, Throttle = input.Throttle, Jump = input.Jump, Descend = input.Descend, Pointer = input.Pointer, Aim = input.Aim };
            return input;
        }

        /// A sound for this player alone, such as their own footsteps or a menu click.
        public void Hear(Sfx sound) => Link.Send(Session.SoundMessage, writer =>
        {
            writer.Write((byte)sound);
            writer.Write(true);
        });
    }
}
