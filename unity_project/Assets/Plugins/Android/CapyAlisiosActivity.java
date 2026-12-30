package com.novvin.capybattle;

import android.app.Activity;
import android.content.Intent;
import android.os.Process;
import androidx.annotation.Keep;
import org.godotengine.godot.Godot;
import org.godotengine.godot.GodotActivity;

/** Own process, same Android task. The launcher remains the Unity activity. */
@Keep
public final class CapyAlisiosActivity extends GodotActivity {
    public static void launch(Activity parent, String id, String file, int hero, int mode, boolean practice) {
        Intent play = new Intent(parent, CapyAlisiosActivity.class);
        play.putExtra("unity_pid", Process.myPid());
        // Android release templates only accept packs inside the APK's assets.
        play.putExtra("command_line_params", new String[]{
            "--main-pack", "res://Alisios.zip", "--fullscreen", "--", "--sesion=" + id,
            "--salida=" + file, "--heroe=" + hero, "--modo=" + mode,
            practice ? "--practica-ave" : "--partida"
        });
        parent.startActivity(play);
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
