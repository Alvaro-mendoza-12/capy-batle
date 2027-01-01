package com.novvin.capybattle;

import android.graphics.Bitmap;
import android.os.Handler;
import android.os.Looper;
import android.os.SystemClock;
import android.view.KeyEvent;
import android.view.MotionEvent;
import android.view.PixelCopy;
import android.view.SurfaceView;
import android.view.View;
import com.unity3d.player.UnityPlayerActivity;

// Lab compatibility only. A full Unity build keeps the animated character live
// and uses UnityPlayerActivity directly. Never intercept the game's button.
public final class CapyDeckActivity extends UnityPlayerActivity implements CapyAlisiosActivity.LegacyDeck {
    private final Handler ui=new Handler(Looper.getMainLooper());
    private Bitmap deck;
    private int press;
    private long pressedAt;
    private boolean copying;

    @Override public boolean dispatchTouchEvent(MotionEvent e) {
        if (e.getActionMasked()==MotionEvent.ACTION_DOWN) {
            View root=getWindow().getDecorView();
            if (root.getWidth()>root.getHeight() && e.getX()>root.getWidth()*.68f
                    && e.getY()>root.getHeight()*.76f && !CapyAlisiosActivity.searching(this)) {
                remember(root);
            }
        }
        return super.dispatchTouchEvent(e);
    }

    // Read only this game's own SurfaceView before Unity handles the press.
    // There is no disk cache and no copy of the screen of another application.
    private void remember(View root) {
        if (copying) return;
        forget();
        SurfaceView surface=CapyAlisiosActivity.surface(root);
        if (surface==null || !surface.getHolder().getSurface().isValid()) return;
        int w=Math.min(1600,surface.getWidth());
        int h=Math.max(1,surface.getHeight()*w/surface.getWidth());
        Bitmap buffer=Bitmap.createBitmap(w,h,Bitmap.Config.ARGB_8888);
        final int token=press;
        copying=true;
        pressedAt=SystemClock.elapsedRealtime();
        try {
            PixelCopy.request(surface,buffer,result->{
                copying=false;
                if (result==PixelCopy.SUCCESS && token==press && usable(buffer)) {
                    deck=buffer;
                    ui.postDelayed(()->{if (token==press) forget();},3500);
                } else buffer.recycle();
            },ui);
        } catch (IllegalArgumentException ex) {copying=false;buffer.recycle();}
    }

    // Reject an empty portrait even if the surrounding HUD and sky are intact.
    static boolean usable(Bitmap frame) {
        int dark=0;
        for(int y=0;y<12;y++) for(int x=0;x<12;x++) {
            int p=frame.getPixel((int)(frame.getWidth()*(.39f+.02f*x)),
                                 (int)(frame.getHeight()*(.225f+.05f*y)));
            if ((p>>>24)<150 || ((p>>16)&255)+((p>>8)&255)+(p&255)<42) dark++;
        }
        return dark<72;
    }

    private void forget() {
        press++;
        if (deck!=null) {deck.recycle();deck=null;}
    }

    @Override public Bitmap takeDeck() {
        if (SystemClock.elapsedRealtime()-pressedAt>3500) forget();
        press++;
        Bitmap result=deck;
        deck=null;
        return result;
    }

    @Override public boolean dispatchKeyEvent(KeyEvent e) {
        if(e.getKeyCode()==KeyEvent.KEYCODE_BACK && CapyAlisiosActivity.searching(this)) {
            if(e.getAction()==KeyEvent.ACTION_UP) CapyAlisiosActivity.cancelFrom(this);
            return true;
        }
        return super.dispatchKeyEvent(e);
    }

    @Override protected void onPause() {
        forget();
        CapyAlisiosActivity.cancelFrom(this);
        super.onPause();
    }

    @Override public void searchCancelled() {
        // The old C# coroutine waits for OnApplicationPause before releasing
        // the button. Signal only Unity, without launching the island engine.
        if (mUnityPlayer!=null) {
            mUnityPlayer.pause();
            mUnityPlayer.resume();
        }
    }
}
