"""Regression coverage for Studio serving USB on a second local adb port."""
import subprocess
import unittest
from unittest.mock import patch

import measure_android_frames as frames


class AndroidFrameSamplingTests(unittest.TestCase):
    def test_island_activity_is_not_measured_using_the_paused_lobby(self):
        package = "com.novvin.capybattle"
        unity = f"SurfaceView[{package}/com.unity3d.player.UnityPlayerActivity](BLAST)#104"
        godot = f"SurfaceView[{package}/.CapyAlisiosActivity](BLAST)#118"
        both = unity + "\n" + godot
        focus = lambda *args: "mWakefulness=Awake" if args[1]=="power" else (
            "mCurrentFocus=Window{432 u0 "+package+"/.CapyAlisiosActivity}")
        active = frames.require_game_foreground(focus, package)
        self.assertEqual(active, ".CapyAlisiosActivity")
        self.assertEqual(godot, frames.unity_layer_name(both,package,active))
        self.assertEqual(godot, frames.unity_layer_name(both,package,package+active))
        self.assertEqual(unity, frames.unity_layer_name(both,package,"com.unity3d.player.UnityPlayerActivity"))
        self.assertIsNone(frames.unity_layer_name(both,package))
        self.assertIsNone(frames.unity_layer_name(unity,package,active))

    def test_existing_studio_server_owns_device(self):
        def run(command, **_):
            if command[0] == "powershell.exe":
                return subprocess.CompletedProcess(command, 0, "5038\n5037\n")
            devices = "test-serial\tdevice\n" if command[2] == "5038" else "List of devices attached\n"
            return subprocess.CompletedProcess(command, 0, devices)
        with patch.object(frames.sys, "platform", "win32"), patch.object(frames.subprocess, "run", side_effect=run):
            self.assertEqual("5038", frames.device_port("test-serial", adb="studio-adb"))

    def test_offline_and_rival_serial_are_not_selected(self):
        result = subprocess.CompletedProcess([], 0, "test-serial\toffline\nother\tdevice\n")
        with patch.object(frames.subprocess, "run", return_value=result) as run, self.assertRaises(SystemExit):
            frames.device_port("test-serial", "5038", "studio-adb")
        self.assertEqual(1, run.call_count)

    def test_locked_or_covered_game_is_not_a_frame_sample(self):
        def shell(*args):
            command = " ".join(args)
            return {
                "dumpsys power": "mWakefulness=Awake",
                "dumpsys window displays": "mCurrentFocus=Window{1 u0 systemui/Lockscreen}",
                "dumpsys window policy": "  showing=true",
                "dumpsys activity activities": "ResumedActivity: ActivityRecord{42 u0 test.game/Game}",
            }[command]
        with self.assertRaises(SystemExit):
            frames.require_game_foreground(shell, "test.game")

    def test_android16_keeps_surface_id_and_removes_hierarchy_metadata(self):
        layer = "128998e SurfaceView[test.game/Game](BLAST)#135"
        listing = "RequestedLayerState{Background for " + layer + " parentId=134}\nRequestedLayerState{" + layer + " parentId=134 z=0}"
        self.assertEqual(layer, frames.unity_layer_name(listing, "test.game"))
        self.assertIsNone(frames.unity_layer_name(listing, "another.game"))

    def test_android14_surface_name_stays_intact(self):
        layer = "SurfaceView[test.game/Game](BLAST)#135"
        self.assertEqual(layer, frames.unity_layer_name(layer, "test.game"))

    def test_unlocked_android14_resumed_activity_format(self):
        answers = {
            ("dumpsys", "power"): "mWakefulness=Awake",
            ("dumpsys", "window", "displays"): "mCurrentFocus=null",
            ("dumpsys", "window", "policy"): "  showing=false",
            ("dumpsys", "activity", "activities"): "ResumedActivity: ActivityRecord{42 u0 test.game/Game}",
        }
        frames.require_game_foreground(lambda *keys: answers[keys], "test.game")
