package com.idlefactory.player;

import android.content.pm.ActivityInfo;

import com.unity3d.player.UnityPlayerGameActivity;

/**
 * Android entry activity that keeps the game in portrait (F007 FR-011b, T700; it replaced the T058 activity that followed device rotation).
 *
 * <p>The game is portrait only on phones and tablets. This activity replaces every orientation request, including the one the Unity player makes at
 * launch and any script-set {@code Screen.orientation}, with {@code portrait}, so a rotated device or a script never turns the window. Unity still
 * receives configuration changes (for example a tablet that is resized), so the safe area and layout follow. The player settings lock portrait too
 * (guarded by an Edit Mode test); this override is the second line for the GameActivity entry.
 */
public class IdleFactoryGameActivity extends UnityPlayerGameActivity
{
    @Override
    public void setRequestedOrientation(int requestedOrientation)
    {
        super.setRequestedOrientation(ActivityInfo.SCREEN_ORIENTATION_PORTRAIT);
    }
}
