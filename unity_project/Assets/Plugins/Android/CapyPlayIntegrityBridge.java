package com.novvin.capybattle.security;

import android.app.Activity;
import android.util.Log;

import com.google.android.play.core.integrity.IntegrityManager;
import com.google.android.play.core.integrity.IntegrityManagerFactory;
import com.google.android.play.core.integrity.IntegrityServiceException;
import com.google.android.play.core.integrity.IntegrityTokenRequest;
import com.unity3d.player.UnityPlayer;

/**
 * Real Android Google Play Integrity API bridge (com.google.android.play:integrity:1.4.0).
 * Requests a cryptographic Play Integrity token bound to a single-use server-issued nonce
 * and sends the encrypted JWE token back to Unity for authoritative backend decryption.
 */
public final class CapyPlayIntegrityBridge {
    private static final String TAG = "CapyPlayIntegrity";

    private CapyPlayIntegrityBridge() {}

    public static boolean isIntegrityApiLinked() {
        try {
            Class.forName("com.google.android.play.core.integrity.IntegrityManagerFactory");
            return true;
        } catch (Throwable ignored) {
            return false;
        }
    }

    public static void requestIntegrityToken(Activity activity, String unityGoName, String nonce, long cloudProjectNumber) {
        if (activity == null || unityGoName == null || unityGoName.isEmpty()) return;
        if (nonce == null || nonce.length() < 16) {
            UnityPlayer.UnitySendMessage(unityGoName, "OnPlayIntegrityTokenError", "INVALID_NONCE|Nonce de integridad inválido.");
            return;
        }
        try {
            IntegrityManager manager = IntegrityManagerFactory.create(activity.getApplicationContext());
            IntegrityTokenRequest.Builder builder = IntegrityTokenRequest.builder().setNonce(nonce);
            if (cloudProjectNumber > 0L) {
                builder.setCloudProjectNumber(cloudProjectNumber);
            }
            manager.requestIntegrityToken(builder.build())
                    .addOnSuccessListener(response -> {
                        String token = response != null ? response.token() : "";
                        if (token != null && !token.isEmpty()) {
                            UnityPlayer.UnitySendMessage(unityGoName, "OnPlayIntegrityTokenReceived", token);
                        } else {
                            UnityPlayer.UnitySendMessage(unityGoName, "OnPlayIntegrityTokenError", "EMPTY_TOKEN|Google Play devolvió un token vacío.");
                        }
                    })
                    .addOnFailureListener(e -> {
                        int code = (e instanceof IntegrityServiceException)
                                ? ((IntegrityServiceException) e).getErrorCode()
                                : -100;
                        String msg = e != null && e.getMessage() != null ? e.getMessage().replace("|", " ") : "Error desconocido";
                        Log.w(TAG, "requestIntegrityToken failed (" + code + "): " + msg);
                        UnityPlayer.UnitySendMessage(unityGoName, "OnPlayIntegrityTokenError", code + "|" + msg);
                    });
        } catch (Throwable t) {
            String msg = t.getMessage() != null ? t.getMessage().replace("|", " ") : t.getClass().getSimpleName();
            Log.e(TAG, "Play Integrity bridge invocation failed", t);
            UnityPlayer.UnitySendMessage(unityGoName, "OnPlayIntegrityTokenError", "-1|" + msg);
        }
    }
}
