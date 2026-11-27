"""Regression coverage for Studio serving USB on a second local adb port."""
import subprocess
import unittest
from unittest.mock import patch

import measure_android_frames as frames


class AndroidFrameSamplingTests(unittest.TestCase):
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

    def test_unlocked_android14_resumed_activity_format(self):
        answers = {
            ("dumpsys", "power"): "mWakefulness=Awake",
            ("dumpsys", "window", "displays"): "mCurrentFocus=null",
            ("dumpsys", "window", "policy"): "  showing=false",
            ("dumpsys", "activity", "activities"): "ResumedActivity: ActivityRecord{42 u0 test.game/Game}",
        }
        frames.require_game_foreground(lambda *keys: answers[keys], "test.game")
