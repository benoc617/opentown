import json
import os
import tempfile
import unittest

from vworld import config, wire
from vworld.store import Refused, World


class Settings(unittest.TestCase):
    def test_file_then_environment_over_defaults_and_bad_values_are_refused(self):
        with tempfile.TemporaryDirectory() as folder:
            path = os.path.join(folder, "server.json")

            def load(data, environment=None):
                with open(path, "w") as file:
                    json.dump(data, file)
                return config.load(path, environment or {})

            settings = load({"listen": {"port": 5}, "world_name": "A"}, {"VWORLD_WORLD_NAME": "B", "VWORLD_TLS": "off"})
            self.assertEqual((settings["listen"]["port"], settings["world_name"], settings["tls"]), (5, "B", False))
            for bad in ({"nonsense": 1}, {"tls": "yes"}, {"listen": {"port": 70000}}, {"admin": {"host": "0.0.0.0"}}, {"schema": 2}):
                with self.assertRaises(config.ConfigError, msg=bad):
                    load(bad)


class Exposure(unittest.TestCase):
    def test_the_pages_stay_local_unless_opened_on_purpose(self):
        opened = config.load(None, {"VWORLD_UI_HOST": "0.0.0.0", "VWORLD_UI_ALLOW_REMOTE": "on", "VWORLD_UI_HOSTS": "a.example, b.example",
                                    "VWORLD_BACKUP_HOURS": "6"})
        self.assertEqual((config.load(None, {})["ui"]["host"], opened["ui"]["hosts"], opened["backup"]["every_hours"]),
                         ("127.0.0.1", ["a.example", "b.example"], 6))
        for bad in ({"VWORLD_UI_HOST": "0.0.0.0"}, {"VWORLD_UI_ALB_MODE": "require"}, {"VWORLD_UI_TRUSTED_PROXIES": "nonsense"},
                    {"VWORLD_UI_ALB_MODE": "accept", "VWORLD_UI_ALB_ARN": "arn:aws:x"}):
            with self.assertRaises(config.ConfigError, msg=bad):
                config.load(None, bad)


class Worlds(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.folder = folder.name
        self.world = World.open(self.folder, "Test")

    def join(self, **invite):
        code, _ = self.world.invite(**invite)
        number = self.world.find_invite(code.lower())
        member = self.world.invitee(number, "Sam")
        return member["id"], self.world.redeem(number, member), code

    def test_an_invite_makes_a_member_once_and_the_token_survives_a_reload(self):
        player, token, code = self.join(name="Ada", role="owner", home=1)
        self.assertIsNone(self.world.find_invite(code))
        again = World.open(self.folder, "ignored")
        self.assertEqual(again.authenticate(player, token)["name"], "Ada")
        self.assertIsNone(again.authenticate(player, token + "x"))
        with open(os.path.join(self.folder, "world.json")) as file:
            stored = file.read()
        self.assertNotIn(token, stored)
        self.assertNotIn(code.replace("-", ""), stored)

    def test_each_code_for_a_member_adds_a_device_up_to_four_and_old_worlds_keep_their_token(self):
        player, first, _ = self.join(name="Ada")
        tokens = [first]
        for _ in range(4):
            again, token, _ = self.join(member="ada")
            self.assertEqual(again, player)
            tokens.append(token)
        self.assertEqual([bool(self.world.authenticate(player, t)) for t in tokens], [False, True, True, True, True])

        member = self.world.members[player]
        member["token"] = member.pop("tokens")[-1]
        self.world.save()
        old = World.open(self.folder, "x")
        self.assertTrue(old.authenticate(player, tokens[-1]))
        self.assertNotIn("token", old.members[player])

    def test_rules_about_owners_guests_homes_and_settings(self):
        owner, _, _ = self.join(name="Ada", role="owner")
        for wrong in (lambda: self.world.set_role("Ada", "member"), lambda: self.world.set_banned("Ada", True),
                      lambda: self.world.remove("Ada"), lambda: self.world.set_home("Ada", 4),
                      lambda: self.world.invite(role="guest", home=0), lambda: self.world.set("characters", "no"),
                      lambda: self.world.set("max_players", 5), lambda: self.world.character("../escape"),
                      # The game's own name for a player's own town, however it is spaced or cased.
                      lambda: self.world.set("name", "Local  WORLD")):
            with self.assertRaises(Refused):
                wrong()
        self.world.set("max_players", "2")
        self.assertEqual(self.world.settings["max_players"], 2)

    def test_address_bans_cover_ranges_and_mapped_addresses(self):
        self.world.ban_address("203.0.113.0/24")
        self.assertEqual([self.world.address_banned(a) for a in ("203.0.113.9", "::ffff:203.0.113.9", "198.51.100.1")], [True, True, False])
        self.world.ban_address("203.0.113.0/24", False)
        self.assertEqual(self.world.data["bans"], [])

    def test_backup_and_restore_bring_back_members_and_characters(self):
        player, _, _ = self.join(name="Ada")
        self.world.keep_character(player, json.dumps({"Id": "../../x", "Look": {"Name": "Player 3"}, "Cash": 7}))
        backup = self.world.backup()
        self.world.remove("Ada")
        self.world.restore(backup)
        self.assertEqual(json.loads(self.world.character(player)), {"Id": player, "Look": {"Name": "Ada"}, "Cash": 7})
        self.assertEqual(self.world.member("Ada")["id"], player)

    def test_only_old_automatic_backups_are_pruned_and_bad_archives_change_nothing(self):
        player, _, _ = self.join(name="Ada")
        by_hand = self.world.backup()
        automatic = []
        for stamp in ("20200101", "20200102", "20200103"):
            name = f"{stamp}-000000-abcd-auto.tar.gz"
            os.rename(self.world.backup_path(self.world.backup(automatic=True)), os.path.join(self.folder, "backups", name))
            automatic.append(name)
        self.world.prune_backups(2)
        self.assertEqual(self.world.backups(), [*automatic[1:], by_hand])

        junk = "20200104-000000-abcd.tar.gz"
        with open(os.path.join(self.folder, "backups", junk), "wb") as file:
            file.write(b"not an archive")
        for wrong in (junk, "../world.json", "nothing.tar.gz"):
            with self.assertRaises(Refused):
                self.world.restore(wrong)
        self.assertEqual(self.world.member("Ada")["id"], player)
        self.world.remove("Ada")
        safety = self.world.restore(by_hand)
        self.assertIn(safety, self.world.backups())
        self.assertEqual(self.world.member("Ada")["id"], player)

    def test_unreadable_characters_and_tampered_settings_are_refused(self):
        player, _, _ = self.join(name="Ada")
        for record in ('{"Cash": NaN}', "[1]", "x" * 40000, "[" * 20000):
            with self.assertRaises(Refused):
                self.world.keep_character(player, record)
        path = os.path.join(self.folder, "world.json")
        for tampered in (dict(self.world.data, bans=["nonsense"]), dict(self.world.data, settings={"max_players": 99}),
                         dict(self.world.data, invites={"a": {}})):
            with open(path, "w") as file:
                json.dump(tampered, file)
            with self.assertRaises(Refused):
                World.open(self.folder, "x")

    def test_a_newer_world_file_is_left_alone(self):
        path = os.path.join(self.folder, "world.json")
        with open(path, "w") as file:
            json.dump(dict(self.world.data, schema=99), file)
        with self.assertRaises(Refused):
            World.open(self.folder, "x")


class Wire(unittest.TestCase):
    def test_strings_are_written_as_dotnet_writes_them_and_bad_input_is_refused(self):
        self.assertEqual(wire.text("a" * 200)[:2], bytes([0xC8, 0x01]))
        self.assertEqual(wire.Reader(wire.text("é" * 100)).text(), "é" * 100)
        wire.check_input(wire.NEUTRAL_INPUT)
        nan = b"\x00\x00\xc0\x7f" + wire.NEUTRAL_INPUT[4:]
        for bad in (wire.NEUTRAL_INPUT + b"\0", wire.NEUTRAL_INPUT[:-1], nan):
            with self.assertRaises(wire.BadMessage):
                wire.check_input(bad)


if __name__ == "__main__":
    unittest.main()
