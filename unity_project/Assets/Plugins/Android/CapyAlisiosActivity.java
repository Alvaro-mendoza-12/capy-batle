package com.novvin.capybattle;

import android.app.Activity;
import android.content.Intent;
import android.os.Process;
import android.os.Build;
import android.os.Bundle;
import android.os.SystemClock;
import android.graphics.Color;
import android.graphics.Typeface;
import android.graphics.drawable.GradientDrawable;
import android.view.Gravity;
import android.view.View;
import android.view.ViewGroup;
import android.view.WindowManager;
import android.widget.Chronometer;
import android.widget.LinearLayout;
import android.widget.TextView;
import androidx.annotation.Keep;
import org.godotengine.godot.Godot;
import org.godotengine.godot.GodotActivity;

/** Own process, same Android task. The launcher remains the Unity activity. */
@Keep
public final class CapyAlisiosActivity extends GodotActivity {
    public static void launch(Activity parent, String id, String file, int hero, int mode, boolean practice) {
        Intent play = new Intent(parent, CapyAlisiosActivity.class);
        play.putExtra("started", SystemClock.elapsedRealtime());
        play.putExtra("practice", practice);
        play.putExtra("unity_pid", Process.myPid());
        // Android release templates only accept packs inside the APK's assets.
        play.putExtra("command_line_params", new String[]{
            "--main-pack", "res://Alisios.zip", "--fullscreen", "--edge_to_edge",
            "--disable_godot_splash", "--background_color", "#071a2b", "--", "--sesion=" + id,
            "--salida=" + file, "--heroe=" + hero, "--modo=" + mode,
            practice ? "--practica-ave" : "--partida"
        });
        parent.startActivity(play);
    }

    private LinearLayout overlay;
    private Chronometer clock;

    @Override public void onCreate(Bundle state) {
        super.onCreate(state);
        if (Build.VERSION.SDK_INT >= 28) {
            WindowManager.LayoutParams flags = getWindow().getAttributes();
            flags.layoutInDisplayCutoutMode = Build.VERSION.SDK_INT >= 30
                ? WindowManager.LayoutParams.LAYOUT_IN_DISPLAY_CUTOUT_MODE_ALWAYS
                : WindowManager.LayoutParams.LAYOUT_IN_DISPLAY_CUTOUT_MODE_SHORT_EDGES;
            getWindow().setAttributes(flags);
        }

        // This clock lives on the Android UI thread while the renderer loads.
        overlay = new LinearLayout(this);
        overlay.setOrientation(LinearLayout.VERTICAL);
        overlay.setGravity(Gravity.CENTER);
        overlay.setClickable(true);
        overlay.setBackground(new GradientDrawable(GradientDrawable.Orientation.TL_BR,
                new int[]{0xff123f57, 0xff071a2b}));
        TextView label = new TextView(this);
        label.setText(getIntent().getBooleanExtra("practice", false) ? "Preparando práctica" : "Emparejando");
        label.setTextColor(Color.WHITE);
        label.setTextSize(23);
        label.setTypeface(Typeface.DEFAULT_BOLD);
        overlay.addView(label);
        clock = new Chronometer(this);
        clock.setTypeface(Typeface.MONOSPACE, Typeface.BOLD);
        clock.setTextColor(0xffffcb65);
        clock.setTextSize(38);
        clock.setBase(getIntent().getLongExtra("started", SystemClock.elapsedRealtime()));
        overlay.addView(clock);
        addContentView(overlay, new ViewGroup.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.MATCH_PARENT));
        clock.start();
    }

    // Invoked by Puerto.gd after the first rendered frame, not at engine startup.
    @Keep public void capyReady() {
        runOnUiThread(() -> {
            if (overlay == null || isFinishing()) return;
            clock.stop();
            overlay.setVisibility(View.GONE);
            ((ViewGroup) overlay.getParent()).removeView(overlay);
            overlay = null;
            clock = null;
        });
    }

    @Override public void onGodotMainLoopStarted() {
        // Fallback if an older runtime does not expose AndroidRuntime to GDScript.
        runOnUiThread(() -> {
            if (overlay != null) overlay.postDelayed(this::capyReady, 1800L);
        });
    }

    @Override public void onGodotForceQuit(Godot instance) {
        // GodotActivity's default forceQuit also removes the Android task.
        // A new game needs a fresh Godot singleton. Only retire the isolated
        // :alisios process, leaving the Unity activity and the task intact.
        runOnUiThread(() -> {
            final int pid = Process.myPid();
            final int parent = getIntent().getIntExtra("unity_pid", pid);
            finish();
            if (pid != parent) Process.killProcess(pid);
        });
    }
}
