package com.novvin.capybattle.security;

/**
 * Architectural Android bridge stub for Google Play Integrity API.
 * Remains honestly inactive until com.google.android.play:integrity is added to Gradle,
 * a Google Cloud Project Number is configured, and backend token decryption is deployed.
 */
public final class CapyPlayIntegrityBridge {
    private CapyPlayIntegrityBridge() {}

    public static boolean isIntegrityApiLinked() {
        try {
            Class.forName("com.google.android.play.core.integrity.IntegrityManagerFactory");
            return true;
        } catch (Throwable ignored) {
            return false;
        }
    }
}
