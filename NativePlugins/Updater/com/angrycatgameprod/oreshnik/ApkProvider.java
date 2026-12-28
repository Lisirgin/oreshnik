package com.angrycatgameprod.oreshnik;

import android.content.ContentProvider;
import android.content.ContentValues;
import android.database.Cursor;
import android.net.Uri;
import android.os.ParcelFileDescriptor;

import java.io.File;
import java.io.FileNotFoundException;

/**
 * Минимальный ContentProvider вместо androidx FileProvider: отдаёт установщику
 * только скачанный APK обновления из cacheDir/updates (без внешних зависимостей).
 * URI: content://<package>.apkprovider/<имя файла>
 */
public class ApkProvider extends ContentProvider {
    @Override public boolean onCreate() { return true; }

    @Override public String getType(Uri uri) { return "application/vnd.android.package-archive"; }

    @Override public ParcelFileDescriptor openFile(Uri uri, String mode) throws FileNotFoundException {
        android.content.Context ctx = getContext();
        if (ctx == null) throw new FileNotFoundException("no context");
        String name = uri.getLastPathSegment();
        if (name == null) throw new FileNotFoundException("no name");
        File dir = new File(ctx.getCacheDir(), "updates");
        File file = new File(dir, name);
        try {
            if (!file.exists() || !file.getCanonicalPath().startsWith(dir.getCanonicalPath() + File.separator)) {
                throw new FileNotFoundException(uri.toString());
            }
            return ParcelFileDescriptor.open(file, ParcelFileDescriptor.MODE_READ_ONLY);
        } catch (FileNotFoundException e) {
            throw e;
        } catch (Throwable t) {
            throw new FileNotFoundException(uri.toString());
        }
    }

    @Override public Cursor query(Uri uri, String[] projection, String selection, String[] selectionArgs, String sortOrder) { return null; }

    @Override public Uri insert(Uri uri, ContentValues values) { return null; }

    @Override public int update(Uri uri, ContentValues values, String selection, String[] selectionArgs) { return 0; }

    @Override public int delete(Uri uri, String selection, String[] selectionArgs) { return 0; }
}
