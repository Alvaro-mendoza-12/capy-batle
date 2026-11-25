package com.novvin.capybattle;

import android.app.Activity;
import android.app.ActivityManager;
import android.content.Context;
import android.content.Intent;
import android.content.IntentFilter;
import android.os.BatteryManager;
import android.os.Build;
import android.os.PowerManager;
import android.view.HapticFeedbackConstants;
import android.view.View;

/**
 * Lightweight, zero-permission native Android device diagnostics bridge for CAPY-BATTLE QA.
 * Samples battery level/temperature, Android thermal status (API 29+), and ActivityManager RAM.
 */
public final class CapyDeviceDiagnosticsBridge {
    private CapyDeviceDiagnosticsBridge() {}

    public static String sampleDiagnostics(Activity activity) {
        if (activity == null) {
            return "-1|false|-1.0|UNAVAILABLE|-1|-1|0|unknown";
        }
        Context app = activity.getApplicationContext();

        int batteryPct = -1;
        boolean charging = false;
        float tempC = -1.0f;
        try {
            IntentFilter filter = new IntentFilter(Intent.ACTION_BATTERY_CHANGED);
            Intent status = app.registerReceiver(null, filter);
            if (status != null) {
                int level = status.getIntExtra(BatteryManager.EXTRA_LEVEL, -1);
                int scale = status.getIntExtra(BatteryManager.EXTRA_SCALE, 100);
                if (level >= 0 && scale > 0) {
                    batteryPct = Math.round((level * 100.0f) / scale);
                }
                int plugged = status.getIntExtra(BatteryManager.EXTRA_PLUGGED, 0);
                charging = plugged != 0;
                int tenthsC = status.getIntExtra(BatteryManager.EXTRA_TEMPERATURE, -10);
                if (tenthsC > -10) {
                    tempC = tenthsC / 10.0f;
                }
            }
        } catch (Throwable ignored) {
            // Keep safe defaults on restricted ROMs
        }

        String thermal = "UNSUPPORTED";
        try {
            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.Q) {
                PowerManager pm = (PowerManager) app.getSystemService(Context.POWER_SERVICE);
                if (pm != null) {
                    thermal = thermalStatusName(pm.getCurrentThermalStatus());
                }
            }
        } catch (Throwable ignored) {
            thermal = "UNAVAILABLE";
        }

        long availRamMb = -1;
        long totalRamMb = -1;
        try {
            ActivityManager am = (ActivityManager) app.getSystemService(Context.ACTIVITY_SERVICE);
            if (am != null) {
                ActivityManager.MemoryInfo mi = new ActivityManager.MemoryInfo();
                am.getMemoryInfo(mi);
                availRamMb = mi.availMem / (1024L * 1024L);
                totalRamMb = mi.totalMem / (1024L * 1024L);
            }
        } catch (Throwable ignored) {
            // Keep -1 if unavailable
        }

        String abi = (Build.SUPPORTED_ABIS != null && Build.SUPPORTED_ABIS.length > 0)
            ? Build.SUPPORTED_ABIS[0]
            : "unknown";

        return batteryPct + "|" + charging + "|" + String.format(java.util.Locale.US, "%.1f", tempC)
            + "|" + thermal + "|" + availRamMb + "|" + totalRamMb + "|" + Build.VERSION.SDK_INT + "|" + abi;
    }

    public static int getSmallestScreenWidthDp(Activity activity) {
        if (activity == null) return -1;
        try {
            return activity.getResources().getConfiguration().smallestScreenWidthDp;
        } catch (Throwable ignored) {
            return -1;
        }
    }

    public static void performHaptic(final Activity activity, final int kind) {
        if (activity == null) return;
        try {
            activity.runOnUiThread(new Runnable() {
                @Override
                public void run() {
                    try {
                        if (activity.isFinishing() || activity.getWindow() == null) return;
                        View decor = activity.getWindow().getDecorView();
                        if (decor == null) return;
                        int constant = kind == 2
                            ? HapticFeedbackConstants.LONG_PRESS
                            : kind == 1
                                ? HapticFeedbackConstants.VIRTUAL_KEY
                                : HapticFeedbackConstants.KEYBOARD_TAP;
                        decor.performHapticFeedback(constant, HapticFeedbackConstants.FLAG_IGNORE_VIEW_SETTING);
                    } catch (Throwable ignored) {}
                }
            });
        } catch (Throwable ignored) {}
    }

    private static String thermalStatusName(int code) {
        switch (code) {
            case 0: return "NONE";
            case 1: return "LIGHT";
            case 2: return "MODERATE";
            case 3: return "SEVERE";
            case 4: return "CRITICAL";
            case 5: return "EMERGENCY";
            case 6: return "SHUTDOWN";
            default: return "UNKNOWN(" + code + ")";
        }
    }
}
