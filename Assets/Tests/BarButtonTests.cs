using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace OpenTown.Tests
{
    public partial class GameplayTests
    {
        [UnityTest]
        public IEnumerator TheMapAndMenuButtonsPutAwayWhateverIsOnTop()
        {
            var player = game.Players[0];
            // The map, then the menu over it: the map's button closes both, and the menu's opens and closes its own.
            yield return Tap(keys.mKey);
            yield return Tap(keys.tabKey);
            Assert.That((player.MapOpen, player.Panel != null), Is.EqualTo((true, true)));
            yield return Tap(keys.mKey);
            Assert.That((player.MapOpen, player.Panel != null), Is.EqualTo((false, false)));
            yield return Tap(keys.tabKey);
            Assert.That(player.Panel, Is.Not.Null);
            yield return Tap(keys.tabKey);
            Assert.That(player.Panel, Is.Null);
            // A panel that has to be answered stays, whichever button is pressed.
            player.Open(Panels.Characters(game, player));
            yield return Tap(keys.tabKey);
            yield return Tap(keys.mKey);
            Assert.That(player.Panel?.Title, Is.EqualTo("Choose a character"));
            player.Open(null);
        }
    }
}
