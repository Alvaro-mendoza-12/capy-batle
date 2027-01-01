package com.novvin.capybattle;

import android.app.Activity;
import android.app.Application;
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
import android.view.MotionEvent;
import android.view.ViewConfiguration;
import android.graphics.Canvas;
import android.graphics.Paint;
import android.graphics.RectF;
import android.graphics.LinearGradient;
import android.graphics.Shader;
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
import java.io.InputStream;
import java.io.IOException;
import java.util.concurrent.atomic.AtomicInteger;

@Keep
public final class CapyAlisiosActivity extends GodotActivity {
    private static final int SEARCHING=0, OPENING=1, CANCELLED=2, FAILED=3;
    private static final Handler UI = new Handler(Looper.getMainLooper());
    private static volatile Search current; // Per-process. Unity alone owns this reference.
    private static final long SEARCH_WINDOW_MS = 3000L;
    private FrameLayout overlay;
    private boolean leaving, revealed, checking, pendingReveal, readyToCheck;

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

    // Keep this overlay separate from the Unity layout, including the user's
    // button positions. Only the grip moves. The close target never starts a drag.
    private static void drag(View grip, View bar, FrameLayout bounds) {
        grip.setOnTouchListener(new View.OnTouchListener() {
            float x,y,left,top;
            boolean moving;
            final int slop=ViewConfiguration.get(grip.getContext()).getScaledTouchSlop();
            @Override public boolean onTouch(View v, MotionEvent e) {
                switch(e.getActionMasked()) {
                    case MotionEvent.ACTION_DOWN:
                        x=e.getRawX();y=e.getRawY();left=bar.getX();top=bar.getY();
                        moving=false;return true;
                    case MotionEvent.ACTION_MOVE:
                        float dx=e.getRawX()-x,dy=e.getRawY()-y;
                        if (!moving && dx*dx+dy*dy<slop*slop) return true;
                        moving=true;
                        int inset=0;
                        WindowInsets insets=bounds.getRootWindowInsets();
                        if (Build.VERSION.SDK_INT>=28 && insets!=null && insets.getDisplayCutout()!=null) {
                            inset=Math.max(insets.getDisplayCutout().getSafeInsetLeft(),
                                           insets.getDisplayCutout().getSafeInsetRight());
                        }
                        bar.setX(Math.max(inset, Math.min(left+dx,bounds.getWidth()-bar.getWidth()-inset)));
                        bar.setY(Math.max(0, Math.min(top+dy,bounds.getHeight()-bar.getHeight())));
                        return true;
                    case MotionEvent.ACTION_UP:
                        if (!moving) v.performClick();
                        return true;
                    default:return true;
                }
            }
        });
    }
    private static TextView title(Activity a,String value,int size,int color) {
        TextView text=new TextView(a);
        text.setText(value);text.setTextSize(android.util.TypedValue.COMPLEX_UNIT_DIP,size);
        text.setTextColor(color);text.setTypeface(Typeface.DEFAULT_BOLD);text.setSingleLine(true);
        text.setGravity(Gravity.CENTER);
        return text;
    }
    // Only for Lab players built before the Unity bridge supported cancellation.
    // The current player continues to render its own animated, interactive model.
    public interface LegacyDeck {
        Bitmap takeDeck();
        void searchCancelled();
    }

    // The loading screen is independent of the two graphics surfaces. Neither
    // activity needs to read a released Unity texture or persist a screenshot.
    private static final class BoardingArt extends View {
        private final Paint ink = new Paint(Paint.ANTI_ALIAS_FLAG | Paint.FILTER_BITMAP_FLAG);
        private final RectF picture = new RectF();
        private final Typeface display;
        private final String mode;
        private final boolean practice;
        private final Bitmap cover;
        private final long since=SystemClock.elapsedRealtime();
        private int safeLeft, safeRight, safeBottom;
        private Shader shade, horizon;
        private float unit, left, right, bottom;

        BoardingArt(Activity a, boolean training, int team) {
            super(a);
            practice=training;
            mode=training ? "PRÁCTICA" : team==1 ? "DÚOS" : team==2 ? "ESCUADRAS" : "INDIVIDUAL";
            Bitmap art=null;
            try (InputStream stream=a.getAssets().open("Embarque.png")) {
                art=BitmapFactory.decodeStream(stream);
            } catch (IOException ignored) {}
            cover=art;
            Typeface face;
            try { face=Typeface.createFromAsset(a.getAssets(),"Embarque.ttf"); }
            catch (RuntimeException missing) { face=Typeface.create("sans-serif-condensed",Typeface.BOLD_ITALIC); }
            display=face;
            setContentDescription(training ? "Preparando la práctica" : "Cargando Puerto Brisa");
        }

        @Override public WindowInsets onApplyWindowInsets(WindowInsets insets) {
            if (Build.VERSION.SDK_INT>=28 && insets.getDisplayCutout()!=null) {
                safeLeft=insets.getDisplayCutout().getSafeInsetLeft();
                safeRight=insets.getDisplayCutout().getSafeInsetRight();
                safeBottom=insets.getDisplayCutout().getSafeInsetBottom();
            } else {safeLeft=safeRight=safeBottom=0;}
            layoutArt(getWidth(),getHeight());
            return insets;
        }
        @Override protected void onSizeChanged(int w,int h,int oldW,int oldH) { layoutArt(w,h); }
        private void layoutArt(int w,int h) {
            if (w<=0 || h<=0) return;
            unit=Math.min((w-safeLeft-safeRight)/1280f,h/720f);
            left=safeLeft+70*unit;
            right=w-safeRight-70*unit;
            bottom=h-safeBottom-51*unit;
            if(cover!=null) {
                float ratio=cover.getWidth()/(float)cover.getHeight();
                float pw=Math.max(w*.742f,h*ratio), ph=pw/ratio;
                float top=Math.min(0,Math.max(h-ph,h*.53f-ph*.631f));
                picture.set(w-pw,top,w,top+ph);
            }
            shade=new LinearGradient(w*.26f,0,w*.61f,h*.06f,0xff0c2949,0x000c2949,Shader.TileMode.CLAMP);
            horizon=new LinearGradient(0,h*.57f,0,h,0x00051831,0xf9051831,Shader.TileMode.CLAMP);
            invalidate();
        }
        private void text(Canvas c,String value,float y,float size,int color,Typeface face,float spacing) {
            ink.setColor(color); ink.setTextSize(size*unit); ink.setTypeface(face);
            ink.setLetterSpacing(spacing);
            c.drawText(value,left,y,ink);
        }
        @Override protected void onDraw(Canvas c) {
            int w=getWidth(),h=getHeight();
            c.drawColor(0xff0c2949);
            if(cover!=null) c.drawBitmap(cover,null,picture,ink);
            ink.setShader(shade);c.drawRect(0,0,w,h,ink);
            ink.setShader(horizon);c.drawRect(0,0,w,h,ink);ink.setShader(null);
            float u=unit;
            ink.setColor(0xffffbf48);
            c.drawRect(left,h*.23f,left+54*u,h*.23f+5*u,ink);
            text(c,"ALISIOS   /   "+mode,h*.23f+45*u,19,0xffffd37c,Typeface.DEFAULT_BOLD,.11f);
            text(c,practice?"ALA":"PUERTO",h*.23f+148*u,114,Color.WHITE,display,.005f);
            text(c,practice?"AZUL":"BRISA",h*.23f+240*u,114,0xffffc251,display,.005f);
            long elapsed=SystemClock.elapsedRealtime()-since;
            text(c,elapsed>20000 ? "La carga continúa. Pulsa × para volver." :
                 practice ? "Preparando el desafío…" : "Preparando la isla de espera…",
                 bottom-23*u,23,Color.WHITE,Typeface.DEFAULT_BOLD,0);
            ink.setColor(0x70ffffff);
            c.drawRoundRect(left,bottom,right,bottom+5*u,2*u,2*u,ink);
            // Indeterminate sweep. Only an actual presented frame ends the load.
            float span=(right-left)*.24f;
            float pos=left-span+(right-left+span)*((elapsed+295)%1450)/1450f;
            ink.setColor(0xffffbf40);
            c.drawRoundRect(Math.max(left,pos),bottom,Math.min(right,pos+span),bottom+5*u,2*u,2*u,ink);
            postInvalidateDelayed(40);
        }
    }

    private static void cancelButton(View close,Runnable cancel) {
        close.setContentDescription("Cancelar");
        close.setOnClickListener(v->cancel.run());
        // A finger can go down on the last tick and come up on another screen.
        // Commit to cancellation before the scheduled handoff can remove the X.
        close.setOnTouchListener((v,event)->{
            if (event.getActionMasked()==MotionEvent.ACTION_DOWN) v.performClick();
            return true;
        });
    }

    private static FrameLayout boarding(Activity a,boolean practice,int mode,Runnable cancel) {
        FrameLayout screen=new FrameLayout(a);
        screen.setClickable(true);
        screen.addView(new BoardingArt(a,practice,mode),-1,-1);
        View close=new View(a) {
            private final Paint pen=new Paint(Paint.ANTI_ALIAS_FLAG);
            @Override protected void onDraw(Canvas canvas) {
                float x=getWidth()/2f,y=getHeight()/2f,r=x*.27f;
                pen.setStrokeCap(Paint.Cap.ROUND);
                pen.setColor(Color.WHITE);pen.setStrokeWidth(x*.115f);
                canvas.drawLine(x-r,y-r,x+r,y+r,pen);
                canvas.drawLine(x-r,y+r,x+r,y-r,pen);
            }
        };
        close.setBackground(rounded(a,0xb0091f38,24,0x72ffe7af));
        cancelButton(close,cancel);
        FrameLayout.LayoutParams p=new FrameLayout.LayoutParams(dp(a,44),dp(a,44),Gravity.TOP|Gravity.LEFT);
        p.topMargin=dp(a,10);p.leftMargin=dp(a,16);
        close.setOnApplyWindowInsetsListener((v,ins)->{
            int extra=Build.VERSION.SDK_INT>=28 && ins.getDisplayCutout()!=null ?
                ins.getDisplayCutout().getSafeInsetLeft() : 0;
            if (p.leftMargin!=dp(a,16)+extra) {
                p.leftMargin=dp(a,16)+extra;
                v.setLayoutParams(p);
            }
            return ins;
        });
        screen.addView(close,p);
        a.addContentView(screen,new ViewGroup.LayoutParams(-1,-1));
        return screen;
    }

    private static FrameLayout matching(Activity a,Bitmap deck,long start,Runnable cancel) {
        FrameLayout screen=new FrameLayout(a);
        screen.setClickable(true);
        if (deck!=null) {
            ImageView still=new ImageView(a);
            still.setScaleType(ImageView.ScaleType.FIT_XY);
            still.setImageBitmap(deck);
            screen.addView(still,-1,-1);
        }
        final int navy=0xff14253c;
        LinearLayout bar=new LinearLayout(a);
        bar.setGravity(Gravity.CENTER_VERTICAL);
        GradientDrawable gold=new GradientDrawable(GradientDrawable.Orientation.TOP_BOTTOM,
            new int[]{0xffffdf80,0xffffb730});
        gold.setCornerRadius(dp(a,10));
        gold.setStroke(dp(a,1),0xffffe9a9);
        bar.setBackground(gold);
        bar.setElevation(dp(a,4));
        LinearLayout grip=new LinearLayout(a);
        grip.setGravity(Gravity.CENTER);grip.setOrientation(LinearLayout.VERTICAL);
        grip.setPadding(dp(a,10),0,0,0);
        grip.setContentDescription("Mover contador");
        TextView label=title(a,"EMPAREJANDO",10,navy);
        label.setLetterSpacing(.06f);
        grip.addView(label);
        Chronometer clock=new Chronometer(a);
        clock.setBase(start);clock.setGravity(Gravity.CENTER);
        clock.setTextColor(navy);clock.setIncludeFontPadding(false);
        clock.setTextSize(android.util.TypedValue.COMPLEX_UNIT_DIP,17);
        clock.setTypeface(Typeface.MONOSPACE,Typeface.BOLD);
        grip.addView(clock);
        bar.addView(grip,dp(a,116),dp(a,44));
        drag(grip,bar,screen);
        TextView close=title(a,"×",23,navy);
        cancelButton(close,cancel);
        bar.addView(close,dp(a,46),dp(a,46));
        FrameLayout.LayoutParams p=new FrameLayout.LayoutParams(-2,-2,Gravity.TOP|Gravity.CENTER_HORIZONTAL);
        p.topMargin=dp(a,5);
        screen.addView(bar,p);
        a.addContentView(screen,new ViewGroup.LayoutParams(-1,-1));
        clock.start();
        return screen;
    }

    private static void remove(View v) {
        if (v!=null && v.getParent() instanceof ViewGroup) ((ViewGroup)v.getParent()).removeView(v);
    }

    static boolean searching(Activity a) {
        Search s=current;
        return s!=null && s.parent==a && s.state.get()==SEARCHING;
    }
    static void cancelFrom(Activity a) {
        Search s=current;
        if (s!=null && s.parent==a) s.stop(CANCELLED);
    }
    static SurfaceView surface(View v) {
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

    private static final class Search implements Application.ActivityLifecycleCallbacks {
        final Activity parent;
        final String id;
        final Intent play;
        final boolean practice, live;
        final int mode;
        final long start=SystemClock.elapsedRealtime();
        final AtomicInteger state=new AtomicInteger(SEARCHING);
        FrameLayout hud,closing;
        Search(Activity a, String key, String file, int hero, int mode, boolean training, boolean supportsCancel) {
            live=supportsCancel;this.mode=mode;
            parent=a; id=key; practice=training;
            play=new Intent(a,CapyAlisiosActivity.class);
            play.addFlags(Intent.FLAG_ACTIVITY_NO_ANIMATION);
            play.putExtra("practice",practice);
            play.putExtra("mode",mode);
            play.putExtra("unity_pid",Process.myPid());
            play.putExtra("command_line_params",new String[]{
                "--main-pack", "res://Alisios.zip", "--fullscreen", "--edge_to_edge",
                "--disable_godot_splash", "--", "--sesion=" + id,
                "--salida=" + file, "--heroe=" + hero, "--modo=" + mode,
                practice ? "--practica-ave" : "--partida"
            });
        }
        void begin() {
            if (current!=this || state.get()!=SEARCHING) return;
            if (parent.isFinishing() || parent.isDestroyed()) {stop(FAILED);return;}
            if (practice) {prepare();return;}
            Bitmap frame=!live && parent instanceof LegacyDeck ? ((LegacyDeck)parent).takeDeck() : null;
            // A legacy player can release its 3D texture on the very first frame.
            // Never show a damaged capture, even on a missed or very short press.
            if (!live && frame==null) {
                hud=matching(parent,null,start,()->stop(CANCELLED));
                hud.addView(new BoardingArt(parent,false,mode),0,new FrameLayout.LayoutParams(-1,-1));
            } else hud=matching(parent,frame,start,()->stop(CANCELLED));
            UI.postDelayed(this::prepare,Math.max(0L,start+SEARCH_WINDOW_MS-SystemClock.elapsedRealtime()));
        }
        void prepare() {
            if (current!=this || state.get()!=SEARCHING) return;
            if (parent.isFinishing() || parent.isDestroyed() || !parent.hasWindowFocus()) {stop(CANCELLED);return;}
            FrameLayout previous=hud;
            hud=boarding(parent,practice,mode,()->stop(CANCELLED));
            // Keep the original lobby under the crossfade and the cancel action
            // active all the way through the transition, including its first frame.
            if (previous!=null) {
                hud.setAlpha(0f);
                hud.animate().alpha(1f).setDuration(140).start();
                closing=previous;
            }
            hud.postOnAnimation(()->{
                if (current!=this || state.get()!=SEARCHING || hud==null) return;
                hud.postDelayed(()->{
                    if (current!=this || state.get()!=SEARCHING || hud==null) return;
                    hud.animate().cancel();
                    hud.setAlpha(1f);
                    remove(closing);closing=null;
                    hud.postOnAnimation(this::open);
                },previous!=null ? 150L : 0L);
            });
        }
        void open() {
            if (current!=this || state.get()!=SEARCHING) return;
            if (parent.isFinishing() || parent.isDestroyed() || !parent.hasWindowFocus()) {stop(CANCELLED);return;}
            if (!state.compareAndSet(SEARCHING,OPENING)) return;
            try {
                // A slow cold start may outlive any fixed timeout. Keep the art
                // until Android confirms the deck is no longer on screen.
                parent.getApplication().registerActivityLifecycleCallbacks(this);
                parent.startActivity(play, ActivityOptions.makeCustomAnimation(parent,0,0).toBundle());
                parent.overridePendingTransition(0,0);
            } catch (RuntimeException ex) {state.set(FAILED);dispose();}
        }
        void stop(int result) {
            if (state.compareAndSet(SEARCHING,result)) UI.post(this::dispose);
        }
        @Override public void onActivityCreated(Activity a,Bundle b) {}
        @Override public void onActivityStarted(Activity a) {}
        @Override public void onActivityPaused(Activity a) {}
        @Override public void onActivitySaveInstanceState(Activity a,Bundle b) {}
        @Override public void onActivityStopped(Activity a) {if(a==parent) dispose();}
        @Override public void onActivityDestroyed(Activity a) {if(a==parent) dispose();}
        @Override public void onActivityResumed(Activity a) {if(a==parent) dispose();}

        void dispose() {
            parent.getApplication().unregisterActivityLifecycleCallbacks(this);
            if (!live && current==this) {
                current=null;
                if (state.get()!=OPENING && parent instanceof LegacyDeck && !parent.isFinishing()
                        && !parent.isDestroyed() && parent.hasWindowFocus()) {
                    ((LegacyDeck)parent).searchCancelled();
                }
            }
            remove(closing);closing=null;
            remove(hud);hud=null;
        }
    }

    public static void launch(Activity parent,String id,String file,int hero,int mode,boolean practice) {
        launch(parent,id,file,hero,mode,practice,false);
    }
    public static void launch(Activity parent,String id,String file,int hero,int mode,boolean practice,boolean live) {
        Search previous=current;
        if (previous!=null) previous.stop(CANCELLED);
        Search s=new Search(parent,id,file,hero,mode,practice,live);
        current=s;
        if (live) UI.post(s::begin);
        else UI.postAtFrontOfQueue(s::begin);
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
        if (focus) {
            immersive();
            if (readyToCheck && overlay!=null && !revealed) UI.post(()->checkPresentation(20));
        }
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
        getWindow().setBackgroundDrawable(new android.graphics.drawable.ColorDrawable(0xff0c2949));
        overlay=boarding(this,intent.getBooleanExtra("practice",false),intent.getIntExtra("mode",0),this::leave);
        getOnBackPressedDispatcher().addCallback(this,new androidx.activity.OnBackPressedCallback(true) {
            @Override public void handleOnBackPressed() {
                if (!revealed) leave();
                else {setEnabled(false);getOnBackPressedDispatcher().onBackPressed();}
            }
        });
    }

    @Keep public void capyReady() {
        // A draw callback can precede presentation on a separate SurfaceView.
        runOnUiThread(()->{readyToCheck=true;checkPresentation(20);});
    }
    private void revealIsland() {
        runOnUiThread(()->{
            if (overlay==null || leaving || revealed || pendingReveal || isDestroyed()) return;
            pendingReveal=true;
            // Wait for presentation, not just initialization of the renderer.
            final FrameLayout deck=overlay;
            deck.postOnAnimation(()->deck.postOnAnimation(()->{
                pendingReveal=false;
                if (leaving || revealed || deck!=overlay || isDestroyed()) return;
                if (!hasWindowFocus()) return;
                revealed=true;immersive();
                deck.setClickable(false);
                overlay.animate().alpha(0f).setDuration(220).withEndAction(()->{
                    remove(overlay);overlay=null;
                }).start();
            }));
        });
    }
    @Override public void onGodotMainLoopStarted() {
        super.onGodotMainLoopStarted();
        // Backup for runtimes where AndroidRuntime cannot report frame_post_draw.
        // An elapsed timeout alone is never permission to reveal a blank surface.
        UI.postDelayed(()->{readyToCheck=true;checkPresentation(20);},4000L);
    }
    private final Runnable retryPresentation=()->checkPresentation(1);
    private void checkPresentation(int attempts) {
        if (checking || pendingReveal || leaving || revealed ||
                overlay==null || isDestroyed() || !hasWindowFocus()) return;
        // A very slow renderer can present after the initial burst of checks.
        // Keep the cancel button live and retry at a low frequency until then.
        if (attempts<=0) {
            UI.removeCallbacks(retryPresentation);
            UI.postDelayed(retryPresentation,1000L);
            return;
        }
        UI.removeCallbacks(retryPresentation);
        SurfaceView game=surface(getWindow().getDecorView());
        Runnable again=()->checkPresentation(attempts-1);
        if (game==null || !game.getHolder().getSurface().isValid()) {
            UI.postDelayed(again,500L);return;
        }
        Bitmap sample=Bitmap.createBitmap(12,8,Bitmap.Config.ARGB_8888);
        try {
            checking=true;
            PixelCopy.request(game,sample,status->{
                checking=false;
                int different=0;
                if (status==PixelCopy.SUCCESS) {
                    int first=sample.getPixel(0,0);
                    for (int y=0;y<8;y++) for (int x=0;x<12;x++) {
                        int p=sample.getPixel(x,y);
                        if (Math.abs(Color.green(first)-Color.green(p))+
                            Math.abs(Color.red(first)-Color.red(p))+
                            Math.abs(Color.blue(first)-Color.blue(p))>48) different++;
                    }
                }
                sample.recycle();
                if (different>20 && game.isShown() && game.getHolder().getSurface().isValid())
                    revealIsland();
                else UI.postDelayed(again,150L);
            },UI);
        } catch (IllegalArgumentException ex) {
            checking=false;sample.recycle();UI.postDelayed(again,500L);
        }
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
