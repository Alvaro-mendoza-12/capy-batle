package com.novvin.capybattle.billing;

import android.app.Activity;
import android.util.Log;

import androidx.annotation.NonNull;

import com.android.billingclient.api.AcknowledgePurchaseParams;
import com.android.billingclient.api.BillingClient;
import com.android.billingclient.api.BillingClientStateListener;
import com.android.billingclient.api.BillingFlowParams;
import com.android.billingclient.api.BillingResult;
import com.android.billingclient.api.ConsumeParams;
import com.android.billingclient.api.PendingPurchasesParams;
import com.android.billingclient.api.ProductDetails;
import com.android.billingclient.api.Purchase;
import com.android.billingclient.api.PurchasesUpdatedListener;
import com.android.billingclient.api.QueryProductDetailsParams;
import com.android.billingclient.api.QueryPurchasesParams;
import com.unity3d.player.UnityPlayer;

import org.json.JSONArray;
import org.json.JSONObject;

import java.util.ArrayList;
import java.util.HashMap;
import java.util.HashSet;
import java.util.List;
import java.util.Map;
import java.util.Set;

/**
 * Native Android Google Play Billing bridge for CAPY-BATTLE.
 * Connects to Google Play, fetches localized prices, launches Play checkout sheets,
 * consumes consumable gem packs, acknowledges one-time packs, and restores unconsumed purchases.
 */
public final class CapyPlayBillingBridge implements PurchasesUpdatedListener {
    private static final String TAG = "CapyPlayBilling";
    private static final String PURCHASE_OPTION = "compra";
    private static CapyPlayBillingBridge sInstance;

    private BillingClient billingClient;
    private String unityObjectName = "";
    private String pendingSkusCsv = "";
    private String pendingLaunchSku = "";
    private Activity pendingLaunchActivity;
    private final Map<String, ProductDetails> productMap = new HashMap<>();
    private final Map<String, Purchase> purchasesAwaitingDelivery = new HashMap<>();
    private final Set<String> inFlightTokens = new HashSet<>();

    private CapyPlayBillingBridge() {}

    public static synchronized void initialize(Activity activity, String unityGoName, String skusCsv) {
        if (activity == null) return;
        if (sInstance == null) {
            sInstance = new CapyPlayBillingBridge();
        }
        sInstance.unityObjectName = unityGoName != null ? unityGoName : "";
        sInstance.pendingSkusCsv = skusCsv != null ? skusCsv : "";
        sInstance.connectInternal(activity);
    }

    public static synchronized void queryProducts(String skusCsv) {
        if (sInstance == null) return;
        sInstance.pendingSkusCsv = skusCsv != null ? skusCsv : "";
        sInstance.queryProductsInternal();
    }

    public static synchronized void launchPurchase(Activity activity, String sku) {
        if (sInstance == null || activity == null || sku == null) {
            sendError(sku != null ? sku : "", -1, "Google Play Billing no está inicializado.");
            return;
        }
        sInstance.launchPurchaseInternal(activity, sku);
    }

    public static synchronized void restorePurchases() {
        if (sInstance == null) return;
        sInstance.queryOwnedPurchasesInternal();
    }

    public static synchronized void completePurchase(String sku, String token) {
        completePurchase(sku, token, sku != null && sku.startsWith("gems_"));
    }

    public static synchronized void completePurchase(String sku, String token, boolean isConsumable) {
        if (sInstance != null) sInstance.completePurchaseInternal(sku, token, isConsumable);
    }

    private void connectInternal(Activity activity) {
        if (billingClient != null && billingClient.isReady()) {
            sendState("READY");
            queryProductsInternal();
            queryOwnedPurchasesInternal();
            return;
        }
        try {
            PendingPurchasesParams pendingParams = PendingPurchasesParams.newBuilder()
                    .enableOneTimeProducts()
                    .build();

            billingClient = BillingClient.newBuilder(activity.getApplicationContext())
                    .setListener(this)
                    .enablePendingPurchases(pendingParams)
                    .enableAutoServiceReconnection()
                    .build();

            billingClient.startConnection(new BillingClientStateListener() {
                @Override
                public void onBillingSetupFinished(@NonNull BillingResult billingResult) {
                    if (billingResult.getResponseCode() == BillingClient.BillingResponseCode.OK) {
                        Log.i(TAG, "Google Play Billing connected.");
                        sendState("READY");
                        queryProductsInternal();
                        queryOwnedPurchasesInternal();
                    } else {
                        Log.w(TAG, "Billing setup failed: " + billingResult.getResponseCode());
                        sendState("UNAVAILABLE|" + billingResult.getResponseCode());
                    }
                }

                @Override
                public void onBillingServiceDisconnected() {
                    Log.w(TAG, "Billing service disconnected.");
                    sendState("DISCONNECTED");
                }
            });
        } catch (Throwable t) {
            Log.e(TAG, "Failed to start BillingClient", t);
            sendState("ERROR|" + t.getMessage());
        }
    }

    private void queryProductsInternal() {
        if (billingClient == null || !billingClient.isReady() || pendingSkusCsv.isEmpty()) return;
        String[] skus = pendingSkusCsv.split(",");
        List<QueryProductDetailsParams.Product> productList = new ArrayList<>();
        for (String raw : skus) {
            String sku = raw.trim();
            if (sku.isEmpty()) continue;
            productList.add(QueryProductDetailsParams.Product.newBuilder()
                    .setProductId(sku)
                    .setProductType(BillingClient.ProductType.INAPP)
                    .build());
        }
        if (productList.isEmpty()) return;

        QueryProductDetailsParams params = QueryProductDetailsParams.newBuilder()
                .setProductList(productList)
                .build();

        billingClient.queryProductDetailsAsync(params, (billingResult, queryProductDetailsResult) -> {
            List<ProductDetails> productDetailsList = queryProductDetailsResult != null
                    ? queryProductDetailsResult.getProductDetailsList()
                    : null;
            if (billingResult.getResponseCode() != BillingClient.BillingResponseCode.OK || productDetailsList == null) {
                Log.w(TAG, "queryProductDetailsAsync failed: " + billingResult.getResponseCode());
                return;
            }
            JSONArray arr = new JSONArray();
            synchronized (productMap) {
                productMap.clear();
                for (ProductDetails details : productDetailsList) {
                    ProductDetails.OneTimePurchaseOfferDetails offer = findPurchaseOption(details);
                    if (offer == null) continue;
                    productMap.put(details.getProductId(), details);
                    try {
                        JSONObject item = new JSONObject();
                        item.put("sku", details.getProductId());
                        item.put("title", details.getName());
                        item.put("price", offer.getFormattedPrice());
                        arr.put(item);
                    } catch (Exception ignored) {}
                }
            }
            sendMessage("OnPlayBillingProductsJson", "{\"items\":" + arr.toString() + "}");

            String autoSku;
            Activity autoActivity;
            synchronized (this) {
                autoSku = pendingLaunchSku;
                autoActivity = pendingLaunchActivity;
                pendingLaunchSku = "";
                pendingLaunchActivity = null;
            }
            if (autoSku != null && !autoSku.isEmpty() && autoActivity != null) {
                ProductDetails readyDetails;
                synchronized (productMap) {
                    readyDetails = productMap.get(autoSku);
                }
                if (readyDetails != null) {
                    launchBillingFlowForDetails(autoActivity, autoSku, readyDetails);
                } else {
                    sendError(autoSku, BillingClient.BillingResponseCode.ITEM_UNAVAILABLE,
                            "Paquete aún pendiente de activación en Google Play Console (" + autoSku + ").");
                }
            }
        });
    }

    private void launchPurchaseInternal(Activity activity, String sku) {
        if (billingClient == null || !billingClient.isReady()) {
            synchronized (this) {
                pendingLaunchSku = sku;
                pendingLaunchActivity = activity;
            }
            connectInternal(activity);
            return;
        }
        ProductDetails details;
        synchronized (productMap) {
            details = productMap.get(sku);
        }
        if (details == null) {
            synchronized (this) {
                pendingLaunchSku = sku;
                pendingLaunchActivity = activity;
            }
            queryProductsInternal();
            return;
        }
        launchBillingFlowForDetails(activity, sku, details);
    }

    private ProductDetails.OneTimePurchaseOfferDetails findPurchaseOption(ProductDetails details) {
        List<ProductDetails.OneTimePurchaseOfferDetails> offers = details.getOneTimePurchaseOfferDetailsList();
        if (offers == null) return null;
        for (ProductDetails.OneTimePurchaseOfferDetails offer : offers) {
            if (PURCHASE_OPTION.equals(offer.getPurchaseOptionId()) && offer.getOfferId() == null
                    && offer.getRentalDetails() == null && !offer.getOfferToken().isEmpty()) {
                return offer;
            }
        }
        return null;
    }

    private void launchBillingFlowForDetails(Activity activity, String sku, ProductDetails details) {
        ProductDetails.OneTimePurchaseOfferDetails offer = findPurchaseOption(details);
        if (offer == null) {
            sendError(sku, BillingClient.BillingResponseCode.ITEM_UNAVAILABLE, "Este paquete no está disponible para tu cuenta.");
            return;
        }
        List<BillingFlowParams.ProductDetailsParams> paramsList = new ArrayList<>();
        paramsList.add(BillingFlowParams.ProductDetailsParams.newBuilder()
                .setProductDetails(details)
                .setOfferToken(offer.getOfferToken())
                .build());

        BillingFlowParams flowParams = BillingFlowParams.newBuilder()
                .setProductDetailsParamsList(paramsList)
                .build();

        activity.runOnUiThread(() -> {
            BillingResult result = billingClient.launchBillingFlow(activity, flowParams);
            if (result.getResponseCode() != BillingClient.BillingResponseCode.OK) {
                sendError(sku, result.getResponseCode(),
                        "No se pudo abrir la ventana de compra de Google Play (" + result.getResponseCode() + ").");
            }
        });
    }

    private void queryOwnedPurchasesInternal() {
        if (billingClient == null || !billingClient.isReady()) return;
        QueryPurchasesParams params = QueryPurchasesParams.newBuilder()
                .setProductType(BillingClient.ProductType.INAPP)
                .build();
        billingClient.queryPurchasesAsync(params, (billingResult, purchases) -> {
            int restored = 0;
            if (billingResult.getResponseCode() == BillingClient.BillingResponseCode.OK && purchases != null) {
                for (Purchase purchase : purchases) {
                    if (purchase.getPurchaseState() == Purchase.PurchaseState.PURCHASED) restored++;
                    handlePurchase(purchase);
                }
            }
            sendMessage("OnPlayBillingRestoreCompleted", String.valueOf(restored));
        });
    }

    @Override
    public void onPurchasesUpdated(@NonNull BillingResult billingResult, List<Purchase> purchases) {
        int code = billingResult.getResponseCode();
        if (code == BillingClient.BillingResponseCode.OK && purchases != null) {
            for (Purchase purchase : purchases) {
                handlePurchase(purchase);
            }
        } else if (code == BillingClient.BillingResponseCode.USER_CANCELED) {
            sendMessage("OnPlayBillingPurchaseCanceled", pendingLaunchSku != null ? pendingLaunchSku : "");
        } else {
            sendError("", code, "No se completó la compra en Google Play (código " + code + ").");
        }
    }

    private void handlePurchase(Purchase purchase) {
        if (purchase == null || purchase.getProducts().size() != 1) return;
        String sku = purchase.getProducts().get(0);
        if (!isCatalogSku(sku)) return;
        int state = purchase.getPurchaseState();
        if (state == Purchase.PurchaseState.PENDING) {
            sendMessage("OnPlayBillingPurchasePending", sku + "|Compra pendiente de confirmación en Google Play. Recibirás tu paquete al aprobarse.");
            return;
        }
        if (state != Purchase.PurchaseState.PURCHASED) return;

        String token = purchase.getPurchaseToken();
        if (token == null || token.isEmpty()) return;
        synchronized (inFlightTokens) {
            if (inFlightTokens.contains(token)) return;
            purchasesAwaitingDelivery.put(token, purchase);
        }
        String orderId = purchase.getOrderId() != null ? purchase.getOrderId().replace("|", "") : "";
        sendMessage("OnPlayBillingPurchaseReceived", sku + "|" + token + "|" + orderId);
    }

    private boolean isCatalogSku(String sku) {
        for (String candidate : pendingSkusCsv.split(",")) {
            if (candidate.trim().equals(sku)) return true;
        }
        return false;
    }

    private void completePurchaseInternal(String sku, String token, boolean isConsumable) {
        if (token == null || sku == null || billingClient == null || !billingClient.isReady()) return;
        synchronized (inFlightTokens) {
            Purchase pending = purchasesAwaitingDelivery.get(token);
            if (pending == null || !pending.getProducts().contains(sku) || !inFlightTokens.add(token)) return;
            if (!isConsumable && pending.isAcknowledged()) {
                purchasesAwaitingDelivery.remove(token);
                inFlightTokens.remove(token);
                return;
            }
        }
        if (isConsumable) {
            ConsumeParams consumeParams = ConsumeParams.newBuilder()
                    .setPurchaseToken(token)
                    .build();
            billingClient.consumeAsync(consumeParams, (result, outToken) -> finishPurchase(sku, token, result));
        } else {
            AcknowledgePurchaseParams ackParams = AcknowledgePurchaseParams.newBuilder()
                    .setPurchaseToken(token)
                    .build();
            billingClient.acknowledgePurchase(ackParams, result -> finishPurchase(sku, token, result));
        }
    }

    private void finishPurchase(String sku, String token, BillingResult result) {
        int code = result.getResponseCode();
        synchronized (inFlightTokens) {
            inFlightTokens.remove(token);
            if (code == BillingClient.BillingResponseCode.OK || code == BillingClient.BillingResponseCode.ITEM_NOT_OWNED) {
                purchasesAwaitingDelivery.remove(token);
                return;
            }
        }
        sendError(sku, code, "El contenido está guardado. Google Play volverá a comprobar la confirmación.");
    }

    private void sendState(String payload) {
        sendMessage("OnPlayBillingState", payload);
    }

    private static void sendError(String sku, int code, String message) {
        if (sInstance == null) return;
        String safeMsg = message != null ? message.replace("|", " ") : "";
        sInstance.sendMessage("OnPlayBillingPurchaseError", sku + "|" + code + "|" + safeMsg);
    }

    private void sendMessage(String method, String payload) {
        if (unityObjectName == null || unityObjectName.isEmpty()) return;
        try {
            UnityPlayer.UnitySendMessage(unityObjectName, method, payload != null ? payload : "");
        } catch (Throwable t) {
            Log.e(TAG, "UnitySendMessage failed: " + method, t);
        }
    }
}
