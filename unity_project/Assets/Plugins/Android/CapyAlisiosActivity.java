package com.novvin.capybattle;

import android.app.Activity;
import android.content.Intent;
import androidx.annotation.Keep;
import org.godotengine.godot.Godot;
import org.godotengine.godot.GodotActivity;

/** Own process, same Android task. The launcher remains the Unity activity. */
@Keep
public final class CapyAlisiosActivity extends GodotActivity {
    public static void launch(Activity parent, String zip, String id, String file, int hero, int mode, boolean practice) {
        Intent play = new Intent(parent, CapyAlisiosActivity.class);
        play.putExtra("command_line_params", new String[]{
            "--main-pack", zip, "--fullscreen", "--", "--sesion=" + id,
            "--salida=" + file, "--heroe=" + hero, "--modo=" + mode,
            practice ? "--practica-ave" : "--partida"
        });
        parent.startActivity(play);
    }

    @Override public void onGodotForceQuit(Godot instance) {
        // GodotActivity's default forceQuit also removes the Android task.
        runOnUiThread(this::finish);
    }
}
