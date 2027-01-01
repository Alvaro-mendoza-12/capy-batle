package com.novvin.capybattle;
import static org.junit.Assert.*;
import static org.robolectric.Shadows.shadowOf;
import org.junit.Test;
import org.junit.runner.RunWith;
import org.robolectric.Robolectric;
import org.robolectric.RobolectricTestRunner;
import org.robolectric.annotation.*;
import android.app.Activity;
import android.content.res.AssetManager;
import android.graphics.*;
import android.os.Looper;
import android.view.*;
import android.widget.*;
import java.io.*;
import java.lang.reflect.*;
import java.time.Duration;

@RunWith(RobolectricTestRunner.class)
@Config(sdk=34,manifest=Config.NONE,qualifiers="w823dp-h360dp-land-xhdpi")
@GraphicsMode(GraphicsMode.Mode.NATIVE)
@LooperMode(LooperMode.Mode.PAUSED)
public class DeckTest {
    public static class Lobby extends Activity implements CapyAlisiosActivity.LegacyDeck {
        int cancelled;
        Bitmap deck;
        public Bitmap takeDeck(){return deck;}
        public void searchCancelled(){cancelled++;}
        public boolean hasWindowFocus(){return true;}
    }
    Lobby host() throws Exception {
        Lobby a=Robolectric.buildActivity(Lobby.class).setup().get();
        AssetManager assets=a.getAssets();
        AssetManager.class.getMethod("addAssetPath",String.class).invoke(assets,new File("testassets.zip").getCanonicalPath());
        assertTrue(assets.open("Embarque.png").read()>0);
        return a;
    }
    Bitmap render(View v,int w,int h,String file) throws Exception {
        v.measure(View.MeasureSpec.makeMeasureSpec(w,View.MeasureSpec.EXACTLY),View.MeasureSpec.makeMeasureSpec(h,View.MeasureSpec.EXACTLY));
        v.layout(0,0,w,h);
        Bitmap b=Bitmap.createBitmap(w,h,Bitmap.Config.ARGB_8888);
        v.draw(new Canvas(b));
        try(FileOutputStream o=new FileOutputStream(file)){b.compress(Bitmap.CompressFormat.PNG,100,o);}
        return b;
    }
    @Test public void illustration() throws Exception {
        Lobby a=host();
        Method m=CapyAlisiosActivity.class.getDeclaredMethod("boarding",Activity.class,boolean.class,int.class,Runnable.class);
        m.setAccessible(true);
        FrameLayout v=(FrameLayout)m.invoke(null,a,false,1,(Runnable)()->{});
        for(int[] size:new int[][]{{1536,686},{1280,720},{1024,768}}) {
            Bitmap b=render(v,size[0],size[1],"loading"+size[0]+".png");
            assertTrue(CapyDeckActivity.usable(b));
        }
    }
    @Test public void badPortrait() throws Exception {
        Bitmap b=Bitmap.createBitmap(1536,686,Bitmap.Config.ARGB_8888);
        b.eraseColor(0xffcaedff);
        assertTrue(CapyDeckActivity.usable(b));
        Paint black=new Paint();black.setColor(Color.BLACK);
        new Canvas(b).drawRect(523,55,1096,628,black);
        assertFalse(CapyDeckActivity.usable(b));
        b.eraseColor(Color.TRANSPARENT);assertFalse(CapyDeckActivity.usable(b));
    }
    @Test public void cancelBeforeHandoff() throws Exception {
        Lobby a=host();
        CapyAlisiosActivity.launch(a,"race","local",3,2,false,true);
        shadowOf(Looper.getMainLooper()).idleFor(Duration.ofMillis(3000));
        CapyAlisiosActivity.cancelSearch("race");
        shadowOf(Looper.getMainLooper()).idleFor(Duration.ofSeconds(1));
        assertNull(shadowOf(a).getNextStartedActivity());
        assertEquals(2,CapyAlisiosActivity.clearSearch("race"));
        assertEquals(0,a.cancelled);
    }

    @Test public void fallbackAndPractice() throws Exception {
        Lobby a=host();
        CapyAlisiosActivity.launch(a,"missing","local",3,1,false);
        shadowOf(Looper.getMainLooper()).idle();
        ViewGroup content=a.findViewById(android.R.id.content);
        FrameLayout v=(FrameLayout)content.getChildAt(content.getChildCount()-1);
        assertFalse(v.getChildAt(0) instanceof ImageView);
        CapyAlisiosActivity.cancelFrom(a);
        shadowOf(Looper.getMainLooper()).idleFor(Duration.ofMillis(50));
        assertEquals(1,a.cancelled);
        CapyAlisiosActivity.launch(a,"practice","local",6,0,true,true);
        shadowOf(Looper.getMainLooper()).idleFor(Duration.ofMillis(300));
        android.content.Intent go=shadowOf(a).getNextStartedActivity();
        assertNotNull(go);
        assertTrue(go.getBooleanExtra("practice",false));
        assertTrue(java.util.Arrays.asList(go.getStringArrayExtra("command_line_params")).contains("--practica-ave"));
        shadowOf(Looper.getMainLooper()).idleFor(Duration.ofSeconds(4));
        assertNull(shadowOf(a).getNextStartedActivity());
    }

    @Test public void pressXOnLastTick() throws Exception {
        Lobby a=host();
        a.deck=BitmapFactory.decodeFile("../cubierta.png");
        CapyAlisiosActivity.launch(a,"late","local",3,1,false);
        shadowOf(Looper.getMainLooper()).idleFor(Duration.ofMillis(2999));
        ViewGroup content=a.findViewById(android.R.id.content);
        FrameLayout v=(FrameLayout)content.getChildAt(content.getChildCount()-1);
        View close=((ViewGroup)v.getChildAt(1)).getChildAt(1);
        MotionEvent down=MotionEvent.obtain(2999,2999,MotionEvent.ACTION_DOWN,10,10,0);
        try {assertTrue(close.dispatchTouchEvent(down));}finally {down.recycle();}
        shadowOf(Looper.getMainLooper()).idleFor(Duration.ofSeconds(4));
        assertEquals(1,a.cancelled);
        assertNull(shadowOf(a).getNextStartedActivity());
    }

    @Test public void coldStartKeepsArtUntilStopped() throws Exception {
        Lobby a=host();
        a.deck=BitmapFactory.decodeFile("../cubierta.png");
        ViewGroup content=a.findViewById(android.R.id.content);
        int original=content.getChildCount();
        CapyAlisiosActivity.launch(a,"cold","local",3,1,false);
        shadowOf(Looper.getMainLooper()).idleFor(Duration.ofSeconds(8));
        assertEquals(original+1,content.getChildCount());
        assertNotNull(shadowOf(a).getNextStartedActivity());
        assertNull(shadowOf(a).getNextStartedActivity());
        java.lang.reflect.Method stopped=android.app.Application.class.getDeclaredMethod("dispatchActivityStopped",Activity.class);
        stopped.setAccessible(true);
        stopped.invoke(a.getApplication(),a);
        assertEquals(original,content.getChildCount());
    }

    @Test public void cancelAndRetry() throws Exception {
        Lobby a=host();
        a.deck=BitmapFactory.decodeFile("../cubierta.png");
        CapyAlisiosActivity.launch(a,"first","local",3,1,false);
        shadowOf(Looper.getMainLooper()).idle();
        assertTrue(CapyAlisiosActivity.searching(a));
        ViewGroup content=a.findViewById(android.R.id.content);
        FrameLayout v=(FrameLayout)content.getChildAt(content.getChildCount()-1);
        render(v,1536,686,"matching.png");
        assertTrue(v.getChildAt(0) instanceof ImageView);
        View close=((ViewGroup)v.getChildAt(1)).getChildAt(1);
        assertTrue(close.performClick());
        shadowOf(Looper.getMainLooper()).idleFor(Duration.ofSeconds(4));
        assertEquals(1,a.cancelled);assertNull(shadowOf(a).getNextStartedActivity());
        CapyAlisiosActivity.launch(a,"second","local",3,1,false,true);
        shadowOf(Looper.getMainLooper()).idle();
        CapyAlisiosActivity.cancelSearch("first");
        assertTrue(CapyAlisiosActivity.searching(a));
        shadowOf(Looper.getMainLooper()).idleFor(Duration.ofMillis(2800));
        assertNull(shadowOf(a).getNextStartedActivity());
        shadowOf(Looper.getMainLooper()).idleFor(Duration.ofMillis(600));
        android.content.Intent go=shadowOf(a).getNextStartedActivity();
        assertNotNull(go);
        assertTrue(java.util.Arrays.asList(go.getStringArrayExtra("command_line_params")).contains("--heroe=3"));
        assertEquals(1,go.getIntExtra("mode",-1));
        assertNull(shadowOf(a).getNextStartedActivity());
    }
}
