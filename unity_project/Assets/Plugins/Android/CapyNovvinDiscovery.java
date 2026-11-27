package com.novvin.capybattle.auth;

import java.security.KeyFactory;
import java.security.Signature;
import java.security.spec.X509EncodedKeySpec;
import android.util.Base64;

public final class CapyNovvinDiscovery {
    private CapyNovvinDiscovery() {}

    public static boolean verify(String publicKey, String message, String signature) {
        try {
            Signature verifier = Signature.getInstance("SHA256withECDSA");
            verifier.initVerify(KeyFactory.getInstance("EC").generatePublic(new X509EncodedKeySpec(Base64.decode(publicKey, Base64.DEFAULT))));
            verifier.update(Base64.decode(message, Base64.DEFAULT));
            return verifier.verify(Base64.decode(signature, Base64.DEFAULT));
        } catch (Exception invalidSignature) {
            return false;
        }
    }
}
