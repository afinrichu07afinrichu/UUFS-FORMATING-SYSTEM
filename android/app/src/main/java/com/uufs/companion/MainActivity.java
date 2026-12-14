package com.uufs.companion;

import android.app.Activity;
import android.content.Intent;
import android.provider.DocumentsContract;
import android.net.Uri;
import android.os.Bundle;
import android.view.Gravity;
import android.view.View;
import android.widget.Button;
import android.widget.LinearLayout;
import android.widget.ScrollView;
import android.widget.TextView;
import android.widget.Toast;

import androidx.activity.ComponentActivity;
import androidx.activity.result.ActivityResultLauncher;
import androidx.activity.result.contract.ActivityResultContracts;
import androidx.documentfile.provider.DocumentFile;

import java.io.InputStream;
import java.io.OutputStream;
import java.util.ArrayList;
import java.util.HashSet;
import java.util.List;
import java.util.Set;
import java.util.HashMap;
import java.util.Map;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;
import java.util.zip.ZipEntry;
import java.util.zip.ZipOutputStream;

public class MainActivity extends ComponentActivity {
    private final List<Uri> selected = new ArrayList<>();
    private final Set<String> keys = new HashSet<>();
    private final ExecutorService worker = Executors.newSingleThreadExecutor();
    private TextView status, listing;
    private ActivityResultLauncher<String[]> filesPicker;
    private ActivityResultLauncher<Uri> folderPicker;
    private ActivityResultLauncher<String> savePicker;

    @Override public void onCreate(Bundle state) {
        super.onCreate(state);
        filesPicker = registerForActivityResult(new ActivityResultContracts.OpenMultipleDocuments(), uris -> {
            if (uris != null) for (Uri uri : uris) add(uri);
            refresh();
        });
        folderPicker = registerForActivityResult(new ActivityResultContracts.OpenDocumentTree(), uri -> {
            if (uri != null) {
                try { getContentResolver().takePersistableUriPermission(uri, Intent.FLAG_GRANT_READ_URI_PERMISSION); } catch (Exception ignored) {}
                add(uri);
                refresh();
            }
        });
        savePicker = registerForActivityResult(new ActivityResultContracts.CreateDocument("application/zip"), uri -> {
            if (uri != null) createBackup(uri);
        });
        buildUi();
    }

    private void buildUi() {
        LinearLayout root = new LinearLayout(this);
        root.setOrientation(LinearLayout.VERTICAL);
        root.setPadding(28, 36, 28, 28);
        root.setBackgroundColor(0xFF07111F);
        TextView title = new TextView(this);
        title.setText("UUFS  |  USB FILE COMPANION");
        title.setTextColor(0xFF5EEAD4);
        title.setTextSize(22);
        title.setGravity(Gravity.CENTER_VERTICAL);
        root.addView(title);
        TextView intro = new TextView(this);
        intro.setText("Select files or a folder from your phone or an OTG drive. UUFS creates a ZIP copy; it does not upload your files.");
        intro.setTextColor(0xFFEAF2FA);
        intro.setTextSize(15);
        intro.setPadding(0, 18, 0, 18);
        root.addView(intro);
        addButton(root, "Choose files", v -> filesPicker.launch(new String[]{"*/*"}));
        addButton(root, "Choose folder / USB drive", v -> folderPicker.launch(null));
        addButton(root, "Create backup ZIP", v -> {
            if (selected.isEmpty()) { toast("Select files or a folder first."); return; }
            savePicker.launch("UUFS-backup.zip");
        });
        addButton(root, "Clear selection", v -> { selected.clear(); keys.clear(); refresh(); });
        status = new TextView(this);
        status.setTextColor(0xFF5EEAD4);
        status.setPadding(0, 18, 0, 8);
        root.addView(status);
        listing = new TextView(this);
        listing.setTextColor(0xFFCFDCE8);
        listing.setTextSize(13);
        ScrollView scroll = new ScrollView(this);
        scroll.addView(listing);
        root.addView(scroll, new LinearLayout.LayoutParams(-1, 0, 1));
        TextView warning = new TextView(this);
        warning.setText("Safety: formatting erases data and is not included in this release. USB support depends on OTG hardware, Android and the drive format. Verify a backup before relying on it.");
        warning.setTextColor(0xFFFFD18A);
        warning.setPadding(0, 16, 0, 0);
        root.addView(warning);
        setContentView(root);
        refresh();
    }

    private void addButton(LinearLayout root, String text, View.OnClickListener action) {
        Button b = new Button(this);
        b.setText(text);
        b.setAllCaps(false);
        b.setOnClickListener(action);
        root.addView(b, new LinearLayout.LayoutParams(-1, -2));
    }

    private void add(Uri uri) {
        String key = uri.toString();
        if (keys.add(key)) selected.add(uri);
        try { getContentResolver().takePersistableUriPermission(uri, Intent.FLAG_GRANT_READ_URI_PERMISSION); } catch (Exception ignored) {}
    }

    private void refresh() {
        status.setText(selected.size() + " selected item(s)");
        StringBuilder text = new StringBuilder();
        for (Uri uri : selected) {
            DocumentFile doc = documentFor(uri);
            text.append("• ").append(doc != null && doc.getName() != null ? doc.getName() : uri.toString()).append("\n");
        }
        listing.setText(text.length() == 0 ? "No files selected." : text.toString());
    }

    private void createBackup(Uri destination) {
        if (isDestinationInsideSelection(destination)) {
            status.setText("Choose a backup destination outside the selected source files/folder.");
            return;
        }
        status.setText("Creating backup… keep UUFS open.");
        worker.execute(() -> {
            try (OutputStream raw = getContentResolver().openOutputStream(destination);
                 ZipOutputStream zip = new ZipOutputStream(raw)) {
                if (raw == null) throw new IllegalStateException("Cannot open destination.");
                Set<String> usedNames = new HashSet<>();
                for (Uri uri : new ArrayList<>(selected)) {
                    DocumentFile doc = documentFor(uri);
                    if (doc != null) addDocument(doc, uniqueName(safeName(doc.getName()), usedNames), zip, usedNames);
                }
                zip.finish();
                runOnUiThread(() -> status.setText("Backup ZIP created. Extract and verify it before deleting originals."));
            } catch (Exception e) {
                runOnUiThread(() -> status.setText("Backup failed: " + e.getMessage()));
            }
        });
    }

    private boolean isDestinationInsideSelection(Uri destination) {
        for (Uri source : selected) {
            if (source.equals(destination)) return true;
            try {
                if (DocumentsContract.isTreeUri(source)) {
                    String rootId = DocumentsContract.getTreeDocumentId(source);
                    String targetId = DocumentsContract.getDocumentId(destination);
                    if (targetId.equals(rootId) || targetId.startsWith(rootId + "/")) return true;
                }
            } catch (Exception ignored) { }
        }
        return false;
    }

    private DocumentFile documentFor(Uri uri) {
        return DocumentsContract.isTreeUri(uri)
                ? DocumentFile.fromTreeUri(this, uri)
                : DocumentFile.fromSingleUri(this, uri);
    }

    private String uniqueName(String name, Set<String> used) {
        String candidate = name;
        int index = 2;
        while (!used.add(candidate.toLowerCase(java.util.Locale.ROOT))) {
            int dot = name.lastIndexOf('.');
            String base = dot > 0 ? name.substring(0, dot) : name;
            String ext = dot > 0 ? name.substring(dot) : "";
            candidate = base + " (" + index++ + ")" + ext;
        }
        return candidate;
    }

    private void addDocument(DocumentFile doc, String path, ZipOutputStream zip, Set<String> usedNames) throws Exception {
        if (doc.isDirectory()) {
            String prefix = path.endsWith("/") ? path : path + "/";
            zip.putNextEntry(new ZipEntry(prefix));
            zip.closeEntry();
            DocumentFile[] children = doc.listFiles();
            for (DocumentFile child : children) addDocument(child, prefix + uniqueName(safeName(child.getName()), usedNames), zip, usedNames);
        } else if (doc.isFile()) {
            zip.putNextEntry(new ZipEntry(path));
            try (InputStream in = getContentResolver().openInputStream(doc.getUri())) {
                if (in == null) throw new IllegalStateException("Cannot read " + path);
                byte[] buffer = new byte[64 * 1024];
                int count;
                while ((count = in.read(buffer)) != -1) zip.write(buffer, 0, count);
            }
            zip.closeEntry();
        }
    }

    private String safeName(String name) {
        if (name == null || name.trim().isEmpty()) return "unnamed";
        return name.replace("\\", "_").replace("/", "_").replace("..", "_");
    }
    private void toast(String message) { Toast.makeText(this, message, Toast.LENGTH_SHORT).show(); }
    @Override protected void onDestroy() { super.onDestroy(); worker.shutdown(); }
}
