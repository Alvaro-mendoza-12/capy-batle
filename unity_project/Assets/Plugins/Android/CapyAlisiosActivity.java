package com.novvin.capybattle;

import android.app.Activity;
import android.app.ActivityOptions;
import android.content.Intent;
import android.graphics.Bitmap;
import android.graphics.BitmapFactory;
import android.graphics.Color;
import android.graphics.Typeface;
import android.graphics.drawable.GradientDrawable;
import android.os.Build;
import android.os.Bundle;
import android.os.Handler;
import android.os.Looper;
import android.os.Process;
import android.os.SystemClock;
import android.view.Gravity;
import android.view.PixelCopy;
import android.view.SurfaceView;
import android.view.View;
import android.view.ViewGroup;
import android.view.WindowInsets;
import android.view.WindowInsetsController;
import android.view.WindowManager;
import android.widget.Chronometer;
import android.widget.FrameLayout;
import android.widget.ImageView;
import android.widget.LinearLayout;
import android.widget.TextView;
import androidx.annotation.Keep;
import org.godotengine.godot.Godot;
import org.godotengine.godot.GodotActivity;
import java.io.File;
import java.io.FileOutputStream;
import java.io.InputStream;
import java.io.IOException;
import java.util.concurrent.atomic.AtomicInteger;

@Keep
public final class CapyAlisiosActivity extends GodotActivity {
    private static final int SEARCHING=0, OPENING=1, CANCELLED=2, FAILED=3;
    private static final Handler UI = new Handler(Looper.getMainLooper());
    private static volatile Search current; // Per-process. Unity alone owns this reference.
    private FrameLayout overlay;
    private boolean leaving, revealed;

    private static int dp(Activity a, int value) {
        return Math.round(a.getResources().getDisplayMetrics().density * value);
    }

    private static GradientDrawable rounded(Activity a, int color, int radius, int border) {
        GradientDrawable bg=new GradientDrawable();
        bg.setCornerRadius(dp(a,radius));
        bg.setColor(color);
        if (border!=0) bg.setStroke(dp(a,1),border);
        return bg;
    }

    // The same compact control is used on both surfaces. Keep elapsed time across the handoff.
    private static FrameLayout panel(Activity a, Bitmap deck, long start, boolean practice, Runnable cancel) {
        FrameLayout screen=new FrameLayout(a);
        screen.setClickable(true);
        if (deck!=null) {
            ImageView still=new ImageView(a);
            still.setScaleType(ImageView.ScaleType.CENTER_CROP);
            still.setImageBitmap(deck);
            screen.addView(still,-1,-1);
        }
        LinearLayout bar=new LinearLayout(a);
        bar.setGravity(Gravity.CENTER_VERTICAL);
        bar.setBackground(rounded(a,0xf312263c,18,0xffe6b861));
        bar.setElevation(dp(a,5));
        bar.setPadding(dp(a,13),dp(a,3),dp(a,4),dp(a,3));
        View dot=new View(a);
        dot.setBackground(rounded(a,0xff74edcc,6,0));
        bar.addView(dot,dp(a,7),dp(a,7));
        TextView label=new TextView(a);
        label.setText(practice?"Práctica":"Emparejando");
        label.setTextColor(Color.WHITE);
        label.setTextSize(13);
        label.setTypeface(Typeface.DEFAULT_BOLD);
        label.setPadding(dp(a,7),0,dp(a,9),0);
        bar.addView(label);
        Chronometer clock=new Chronometer(a);
        clock.setBase(start);
        clock.setTextColor(0xffffd073);
        clock.setTextSize(15);
        clock.setTypeface(Typeface.MONOSPACE,Typeface.BOLD);
        clock.setPadding(0,0,dp(a,11),0);
        bar.addView(clock);
        TextView button=new TextView(a);
        button.setText("Cancelar");
        button.setTextColor(0xff182d43);
        button.setTextSize(13);
        button.setGravity(Gravity.CENTER);
        button.setTypeface(Typeface.DEFAULT_BOLD);
        button.setBackground(rounded(a,0xffffce69,14,0));
        button.setOnClickListener(v -> cancel.run());
        bar.addView(button,dp(a,86),dp(a,40));
        FrameLayout.LayoutParams p=new FrameLayout.LayoutParams(-2,-2,Gravity.TOP|Gravity.CENTER_HORIZONTAL);
        p.topMargin=dp(a,12);
        screen.addView(bar,p);
        a.addContentView(screen,new ViewGroup.LayoutParams(-1,-1));
        clock.start();
        return screen;
    }

    private static void remove(View v) {
        if (v!=null && v.getParent() instanceof ViewGroup) ((ViewGroup)v.getParent()).removeView(v);
    }

    private static SurfaceView surface(View v) {
        if (v instanceof SurfaceView && v.isShown() && v.getWidth()>0 && v.getHeight()>0) return (SurfaceView)v;
        if (v instanceof ViewGroup) {
            ViewGroup g=(ViewGroup)v;
            for (int i=0;i<g.getChildCount();i++) {
                SurfaceView s=surface(g.getChildAt(i));
                if (s!=null) return s;
            }
        }
        return null;
    }

    private static final class Search {
        final Activity parent;
        final String id;
        final Intent play;
        final boolean practice;
        final long start=SystemClock.elapsedRealtime();
        final AtomicInteger state=new AtomicInteger(SEARCHING);
        final File still;
        FrameLayout hud;
        Search(Activity a, String key, String file, int hero, int mode, boolean training) {
            parent=a; id=key; practice=training;
            still=new File(a.getCacheDir(),"deck-"+id+".jpg");
            play=new Intent(a,CapyAlisiosActivity.class);
            play.addFlags(Intent.FLAG_ACTIVITY_NO_ANIMATION);
            play.putExtra("started",start);
            play.putExtra("practice",practice);
            play.putExtra("deck",id);
            play.putExtra("unity_pid",Process.myPid());
            play.putExtra("command_line_params",new String[]{
                "--main-pack", "res://Alisios.zip", "--fullscreen", "--edge_to_edge",
                "--disable_godot_splash", "--", "--sesion=" + id,
                "--salida=" + file, "--heroe=" + hero, "--modo=" + mode,
                practice ? "--practica-ave" : "--partida"
            });
        }
        void begin() {
            if (state.get()!=SEARCHING) return;
            if (parent.isFinishing() || parent.isDestroyed()) {stop(FAILED);return;}
            hud=panel(parent,null,start,practice,()->stop(CANCELLED));
            // Only copy the game's own SurfaceView. Never read the system display.
            SurfaceView game=surface(parent.getWindow().getDecorView());
            UI.postDelayed(this::open,1000);
            if (game==null || !game.getHolder().getSurface().isValid()) {open();return;}
            int w=Math.min(game.getWidth(),1600);
            int h=Math.max(1,w*game.getHeight()/game.getWidth());
            Bitmap frame=Bitmap.createBitmap(w,h,Bitmap.Config.ARGB_8888);
            try {
                PixelCopy.request(game,frame,status->{
                    if (status!=PixelCopy.SUCCESS || state.get()!=SEARCHING) {
                        frame.recycle();open();return;
                    }
                    new Thread(()->{
                        File tmp=new File(still.getPath()+".part");
                        try (FileOutputStream stream=new FileOutputStream(tmp)) {
                            if (frame.compress(Bitmap.CompressFormat.JPEG,95,stream)) {
                                stream.flush();
                                UI.post(()->{if (state.get()!=SEARCHING || !tmp.renameTo(still)) tmp.delete();});
                            } else tmp.delete();
                        } catch (IOException ex) {tmp.delete();}
                        finally {frame.recycle();UI.post(this::open);}
                    },"CapyDeck").start();
                },UI);
            } catch (IllegalArgumentException ex) {frame.recycle();open();}
        }
        void open() {
            if (current!=this || state.get()!=SEARCHING) return;
            if (parent.isFinishing() || parent.isDestroyed() || !parent.hasWindowFocus()) {stop(CANCELLED);return;}
            if (!state.compareAndSet(SEARCHING,OPENING)) return;
            try {
                parent.startActivity(play, ActivityOptions.makeCustomAnimation(parent,0,0).toBundle());
                parent.overridePendingTransition(0,0);
                UI.postDelayed(()->{ remove(hud);hud=null; },900);
            } catch (RuntimeException ex) {state.set(FAILED);dispose();}
        }
        void stop(int result) {
            if (state.compareAndSet(SEARCHING,result)) UI.post(this::dispose);
        }
        void dispose() {
            remove(hud);hud=null;still.delete();
        }
    }

    public static void launch(Activity parent,String id,String file,int hero,int mode,boolean practice) {
        Search s=new Search(parent,id,file,hero,mode,practice);
        current=s;
        UI.post(s::begin);
    }
    public static void cancelSearch(String id) {
        Search s=current;
        if (s!=null && id.equals(s.id)) s.stop(CANCELLED);
    }
    public static boolean stopped(String id) {
        Search s=current;
        return s==null || !id.equals(s.id) || s.state.get()>=CANCELLED;
    }
    public static int clearSearch(String id) {
        Search s=current;
        if (s==null || !id.equals(s.id)) return FAILED;
        s.stop(CANCELLED);current=null;UI.post(s::dispose);
        return s.state.get();
    }

    private void immersive() {
        if (Build.VERSION.SDK_INT>=30) {
            getWindow().setDecorFitsSystemWindows(false);
            WindowInsetsController c=getWindow().getInsetsController();
            if (c!=null) {
                c.setSystemBarsBehavior(WindowInsetsController.BEHAVIOR_SHOW_TRANSIENT_BARS_BY_SWIPE);
                c.hide(WindowInsets.Type.systemBars());
            }
        } else {
            getWindow().getDecorView().setSystemUiVisibility(View.SYSTEM_UI_FLAG_IMMERSIVE_STICKY
                |View.SYSTEM_UI_FLAG_LAYOUT_STABLE|View.SYSTEM_UI_FLAG_LAYOUT_FULLSCREEN
                |View.SYSTEM_UI_FLAG_LAYOUT_HIDE_NAVIGATION|View.SYSTEM_UI_FLAG_FULLSCREEN|View.SYSTEM_UI_FLAG_HIDE_NAVIGATION);
        }
    }
    @Override public void onWindowFocusChanged(boolean focus) {
        super.onWindowFocusChanged(focus);
        if (focus) immersive();
    }

    @Override public void onCreate(Bundle state) {
        super.onCreate(state);
        if (Build.VERSION.SDK_INT>=28) {
            WindowManager.LayoutParams flags=getWindow().getAttributes();
            flags.layoutInDisplayCutoutMode=Build.VERSION.SDK_INT>=30
                ? WindowManager.LayoutParams.LAYOUT_IN_DISPLAY_CUTOUT_MODE_ALWAYS
                : WindowManager.LayoutParams.LAYOUT_IN_DISPLAY_CUTOUT_MODE_SHORT_EDGES;
            getWindow().setAttributes(flags);
        }
        immersive();
        Intent intent=getIntent();
        File file=new File(getCacheDir(),"deck-"+intent.getStringExtra("deck")+".jpg");
        Bitmap deck=BitmapFactory.decodeFile(file.getPath());
        file.delete();
        if (deck==null) {
            try (InputStream art=getAssets().open("Cubierta.png")) {deck=BitmapFactory.decodeStream(art);}
            catch (IOException ignored) {}
        }
        overlay=panel(this,deck,intent.getLongExtra("started",SystemClock.elapsedRealtime()),
            intent.getBooleanExtra("practice",false),this::leave);
        getOnBackPressedDispatcher().addCallback(this,new androidx.activity.OnBackPressedCallback(true) {
            @Override public void handleOnBackPressed() {
                if (!revealed) leave();
                else {setEnabled(false);getOnBackPressedDispatcher().onBackPressed();}
            }
        });
    }

    @Keep public void capyReady() {
        runOnUiThread(()->{
            if (overlay==null || leaving || revealed) return;
            // Wait for presentation, not just initialization of the renderer.
            final FrameLayout deck=overlay;
            deck.postOnAnimation(()->deck.postOnAnimation(()->{
                if (leaving || revealed || deck!=overlay) return;
                revealed=true;immersive();
                overlay.animate().alpha(0f).setDuration(220).withEndAction(()->{
                    remove(overlay);overlay=null;
                }).start();
            }));
        });
    }

    @Override public void onGodotMainLoopStarted() {
        UI.postDelayed(this::capyReady,5500L);
    }
    private void leave() {
        if (leaving) return;
        leaving=true;
        final int pid=Process.myPid();
        final int parent=getIntent().getIntExtra("unity_pid",pid);
        finish();
        overridePendingTransition(0,0);
        // Only the isolated game process is retired. Unity retains the selected crew.
        if (pid!=parent) UI.postDelayed(()->Process.killProcess(pid),120);
    }
    @Override public void onGodotForceQuit(Godot instance) {
        runOnUiThread(this::leave);
    }
}
