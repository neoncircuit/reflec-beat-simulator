package com.neoncircuit.reflecbeat;

import android.app.Activity;
import android.app.Fragment;
import android.content.ActivityNotFoundException;
import android.content.ContentResolver;
import android.content.Intent;
import android.database.Cursor;
import android.net.Uri;
import android.os.Bundle;
import android.provider.OpenableColumns;
import android.util.Log;

import java.io.FileOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.io.OutputStream;

/**
 * Opens the file picker of Android and copies the selected file to a path of the game.
 * SongFilePicker.cs calls this, and asks for the result in each frame. The picker gives access
 * to only the file that the player selects, so the app needs no permission.
 */
@SuppressWarnings("deprecation")
public final class SongFilePicker extends Fragment {
    private static final String TAG = "SongFilePicker";
    private static final int REQUEST = 7401;

    private static volatile String result = "";
    private static volatile String fileName = "";
    private static volatile String copyPath;
    private static volatile long maxBytes;

    /**
     * Opens the file picker.
     *
     * @param activity the activity of the game
     * @param path     the file to write
     * @param limit    the copy stops after this number of bytes
     */
    public static void pick(final Activity activity, String path, long limit) {
        result = "";
        fileName = "";
        copyPath = path;
        maxBytes = limit;
        activity.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                try {
                    activity.getFragmentManager().beginTransaction().add(new SongFilePicker(), TAG).commitAllowingStateLoss();
                } catch (IllegalStateException e) {
                    Log.w(TAG, "Cannot open the file picker", e);
                    result = "failed";
                }
            }
        });
    }

    /** Returns "done", "cancel", "no-app", or "failed". Returns an empty text while the player selects a file. */
    public static String getResult() {
        return result;
    }

    /** Returns the name of the selected file. */
    public static String getFileName() {
        return fileName;
    }

    @Override
    public void onCreate(Bundle state) {
        super.onCreate(state);
        if (state != null) {
            // Android closed the app while the picker was open, so the game does not wait for this now.
            return;
        }

        Intent intent = new Intent(Intent.ACTION_OPEN_DOCUMENT);
        intent.addCategory(Intent.CATEGORY_OPENABLE);
        intent.setType("*/*");
        // File apps do not agree on the type of a zip file.
        intent.putExtra(Intent.EXTRA_MIME_TYPES, new String[] {
            "application/zip", "application/x-zip", "application/x-zip-compressed", "application/octet-stream"
        });
        try {
            startActivityForResult(intent, REQUEST);
        } catch (ActivityNotFoundException e) {
            finish("no-app");
        }
    }

    @Override
    public void onActivityResult(int request, int code, Intent data) {
        if (request != REQUEST) {
            return;
        }

        final Uri uri = code == Activity.RESULT_OK && data != null ? data.getData() : null;
        final String path = copyPath;
        if (uri == null || path == null) {
            finish("cancel");
            return;
        }

        // The file can be in cloud storage, so the copy can take some time.
        final ContentResolver resolver = getActivity().getApplicationContext().getContentResolver();
        final long limit = maxBytes;
        new Thread(new Runnable() {
            @Override
            public void run() {
                try {
                    fileName = nameOf(resolver, uri);
                    copy(resolver, uri, path, limit);
                    result = "done";
                } catch (IOException | RuntimeException e) {
                    // A file app can throw any exception here.
                    Log.w(TAG, "Cannot read the file", e);
                    result = "failed";
                }
            }
        }).start();
        remove();
    }

    private void finish(String value) {
        result = value;
        remove();
    }

    private void remove() {
        getFragmentManager().beginTransaction().remove(this).commitAllowingStateLoss();
    }

    private static String nameOf(ContentResolver resolver, Uri uri) {
        try (Cursor cursor = resolver.query(uri, new String[] {OpenableColumns.DISPLAY_NAME}, null, null, null)) {
            String name = cursor != null && cursor.moveToFirst() ? cursor.getString(0) : null;
            return name != null ? name : "";
        }
    }

    private static void copy(ContentResolver resolver, Uri uri, String path, long limit) throws IOException {
        try (InputStream in = resolver.openInputStream(uri); OutputStream out = new FileOutputStream(path)) {
            if (in == null) {
                throw new IOException("The file app gave no data.");
            }

            byte[] buffer = new byte[65536];
            long total = 0;
            int count;
            while (total < limit && (count = in.read(buffer)) > 0) {
                out.write(buffer, 0, count);
                total += count;
            }
        }
    }
}
