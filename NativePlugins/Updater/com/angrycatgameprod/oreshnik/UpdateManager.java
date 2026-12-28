package com.angrycatgameprod.oreshnik;

import android.app.Activity;
import android.content.ClipData;
import android.content.Context;
import android.content.Intent;
import android.net.Uri;
import android.os.Build;
import android.os.Handler;
import android.os.Looper;
import android.provider.Settings;
import android.widget.Toast;

import org.json.JSONObject;

import java.io.ByteArrayOutputStream;
import java.io.File;
import java.io.FileOutputStream;
import java.io.InputStream;
import java.net.HttpURLConnection;
import java.net.URL;
import java.net.URLEncoder;

/**
 * Автообновление Орешника из облачной папки Angry Cat Game Prod на Яндекс.Диске.
 * Порт UpdateManager.kt для Unity-сборки (вызывается из C#: AndroidUpdater).
 *
 * При входе в приложение в фоне:
 *  1) читает публичный Oreshnik/APK/version.json из облака;
 *  2) сравнивает versionCode облака с versionCode установленного APK;
 *  3) если в облаке новее — скачивает APK и запускает установщик.
 * Публичная папка: https://disk.yandex.ru/d/3aw0C5ffVVpwFQ (доступ без OAuth-токена).
 */
public final class UpdateManager {
    private static final String PUBLIC_KEY = "https://disk.yandex.ru/d/3aw0C5ffVVpwFQ";
    private static final String CLOUD_APK_PATH = "/Oreshnik/APK/Oreshnik.apk";
    private static final String CLOUD_VERSION_PATH = "/Oreshnik/APK/version.json";
    private static final String API = "https://cloud-api.yandex.net/v1/disk/public/resources";
    private static final String APK_FILE_NAME = "oreshnik-update.apk";

    private static final Handler main = new Handler(Looper.getMainLooper());
    private static volatile boolean checking = false;
    private static File pendingApk = null;
    private static boolean askedPermission = false;

    private UpdateManager() {}

    /** Вызывать при старте приложения: тихая фоновая проверка и установка обновления. */
    public static void checkOnStart(final Activity activity) {
        if (checking) return;
        checking = true;
        final Context app = activity.getApplicationContext();
        Thread t = new Thread(new Runnable() {
            @Override public void run() {
                try {
                    long remoteCode = fetchRemoteVersionCode();
                    long installedCode = installedVersionCode(app);
                    if (remoteCode > installedCode) {
                        final File apk = downloadApk(app);
                        main.post(new Runnable() {
                            @Override public void run() {
                                pendingApk = apk;
                                try {
                                    Toast.makeText(app, "Найдено обновление ОРЕШНИК — устанавливаем…", Toast.LENGTH_LONG).show();
                                } catch (Throwable ignore) {}
                                installOrAsk(activity);
                            }
                        });
                    }
                } catch (Throwable ignore) {
                    // Нет сети или облако недоступно — работаем как обычно.
                } finally {
                    checking = false;
                }
            }
        });
        t.start();
    }

    /** Вызывать при возврате в приложение: продолжить установку, если ждали разрешение. */
    public static void onHostResume(final Activity activity) {
        final File apk = pendingApk;
        if (apk == null) return;
        if (!apk.exists()) { pendingApk = null; return; }
        if (canInstall(activity)) {
            install(activity, apk);
        } else if (!askedPermission) {
            installOrAsk(activity);
        }
    }

    private static void installOrAsk(Activity activity) {
        File apk = pendingApk;
        if (apk == null) return;
        if (canInstall(activity)) {
            install(activity, apk);
            return;
        }
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O && !askedPermission) {
            askedPermission = true;
            try {
                activity.startActivity(new Intent(Settings.ACTION_MANAGE_UNKNOWN_APP_SOURCES,
                        Uri.parse("package:" + activity.getPackageName())));
            } catch (Throwable ignore) {}
        }
    }

    private static boolean canInstall(Context ctx) {
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) {
            return ctx.getPackageManager().canRequestPackageInstalls();
        }
        return true;
    }

    private static void install(Activity activity, File apk) {
        pendingApk = null;
        askedPermission = false;
        try {
            Uri uri = Uri.parse("content://" + activity.getPackageName() + ".apkprovider/" + apk.getName());
            Intent intent = new Intent(Intent.ACTION_VIEW);
            intent.setDataAndType(uri, "application/vnd.android.package-archive");
            intent.setClipData(ClipData.newRawUri("apk", uri));
            intent.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION | Intent.FLAG_ACTIVITY_NEW_TASK);
            activity.startActivity(intent);
        } catch (Throwable ignore) {}
    }

    private static long installedVersionCode(Context ctx) throws Exception {
        android.content.pm.PackageInfo info = ctx.getPackageManager().getPackageInfo(ctx.getPackageName(), 0);
        if (Build.VERSION.SDK_INT >= 28) {
            return info.getLongVersionCode();
        }
        @SuppressWarnings("deprecation")
        int vc = info.versionCode;
        return (long) vc;
    }

    private static long fetchRemoteVersionCode() throws Exception {
        String text = new String(httpGet(downloadUrl(CLOUD_VERSION_PATH)), "UTF-8");
        return new JSONObject(text).optLong("versionCode", 0L);
    }

    private static File downloadApk(Context ctx) throws Exception {
        File dir = new File(ctx.getCacheDir(), "updates");
        dir.mkdirs();
        File out = new File(dir, APK_FILE_NAME);
        File tmp = new File(dir, APK_FILE_NAME + ".part");
        String href = downloadUrl(CLOUD_APK_PATH);
        HttpURLConnection conn = (HttpURLConnection) new URL(href).openConnection();
        conn.setConnectTimeout(20000);
        conn.setReadTimeout(60000);
        conn.setInstanceFollowRedirects(true);
        try {
            int code = conn.getResponseCode();
            if (code < 200 || code > 299) throw new IllegalStateException("HTTP " + code);
            InputStream input = conn.getInputStream();
            FileOutputStream fo = new FileOutputStream(tmp);
            try {
                byte[] buf = new byte[16384];
                int n;
                while ((n = input.read(buf)) > 0) fo.write(buf, 0, n);
                fo.flush();
            } finally {
                try { input.close(); } catch (Throwable ignore) {}
                try { fo.close(); } catch (Throwable ignore) {}
            }
        } finally {
            conn.disconnect();
        }
        if (tmp.length() < 100000L) {
            tmp.delete();
            throw new IllegalStateException("Скачанный APK повреждён");
        }
        if (out.exists()) out.delete();
        if (!tmp.renameTo(out)) {
            copyFile(tmp, out);
            tmp.delete();
        }
        return out;
    }

    private static void copyFile(File src, File dst) throws Exception {
        InputStream in = new java.io.FileInputStream(src);
        FileOutputStream out = new FileOutputStream(dst);
        try {
            byte[] buf = new byte[16384];
            int n;
            while ((n = in.read(buf)) > 0) out.write(buf, 0, n);
            out.flush();
        } finally {
            try { in.close(); } catch (Throwable ignore) {}
            try { out.close(); } catch (Throwable ignore) {}
        }
    }

    private static String downloadUrl(String path) throws Exception {
        String api = API + "/download?public_key=" + enc(PUBLIC_KEY) + "&path=" + enc(path);
        String json = new String(httpGet(api), "UTF-8");
        return new JSONObject(json).getString("href");
    }

    private static byte[] httpGet(String url) throws Exception {
        HttpURLConnection conn = (HttpURLConnection) new URL(url).openConnection();
        conn.setConnectTimeout(20000);
        conn.setReadTimeout(30000);
        conn.setInstanceFollowRedirects(true);
        try {
            int code = conn.getResponseCode();
            if (code < 200 || code > 299) throw new IllegalStateException("HTTP " + code);
            InputStream input = conn.getInputStream();
            ByteArrayOutputStream bos = new ByteArrayOutputStream();
            byte[] buf = new byte[16384];
            int n;
            try {
                while ((n = input.read(buf)) > 0) bos.write(buf, 0, n);
            } finally {
                try { input.close(); } catch (Throwable ignore) {}
            }
            return bos.toByteArray();
        } finally {
            conn.disconnect();
        }
    }

    private static String enc(String s) throws Exception {
        return URLEncoder.encode(s, "UTF-8");
    }
}
