package com.shenlun.cards;

import android.app.Activity;
import android.app.AlertDialog;
import android.content.DialogInterface;
import android.content.Intent;
import android.graphics.Color;
import android.net.Uri;
import android.os.Bundle;
import android.text.InputType;
import android.view.Gravity;
import android.view.ViewGroup;
import android.widget.EditText;
import android.widget.LinearLayout;
import android.widget.ScrollView;
import android.widget.Toast;

import java.io.BufferedReader;
import java.io.InputStream;
import java.io.InputStreamReader;
import java.io.OutputStream;
import java.text.SimpleDateFormat;
import java.util.Date;
import java.util.Locale;

public class MainActivity extends Activity implements DialogInterface.OnClickListener {
    private static final int REQ_IMPORT_LIB = 101;
    private static final int REQ_EXPORT_LIB = 102;
    private static final int REQ_IMPORT_SAVE = 103;
    private static final int REQ_EXPORT_SAVE = 104;

    private GameView game;
    private String pendingExportContent = "";
    private int dialogMode = 0;
    private EditText[] dialogFields = null;

    public void onClick(DialogInterface d, int which) {
        if (dialogFields == null) return;
        if (dialogMode == 1) {
            String err = game.addCustomFromParts(dialogFields[0].getText().toString(), dialogFields[1].getText().toString(),
                    dialogFields[2].getText().toString(), dialogFields[3].getText().toString(), dialogFields[4].getText().toString());
            if (err != null) toast(err);
            else {
                toast("已加入「我的词库」，不进入官方抽卡池");
                game.invalidate();
            }
        } else if (dialogMode == 2) {
            toast(game.importBatchCore(dialogFields[0].getText().toString()));
            game.invalidate();
        } else if (dialogMode == 3) {
            if (which == DialogInterface.BUTTON_NEUTRAL) game.setSearch("");
            else game.setSearch(dialogFields[0].getText().toString());
            game.invalidate();
        }
    }

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        try {
            getWindow().setStatusBarColor(Color.rgb(17, 43, 38));
            getWindow().setNavigationBarColor(Color.rgb(244, 237, 222));
        } catch (Throwable ignored) { }
        game = new GameView(this);
        setContentView(game);
        game.start();
    }

    @Override
    protected void onDestroy() {
        if (game != null) game.shutdown();
        super.onDestroy();
    }

    @Override
    public void onBackPressed() {
        if (game != null && game.handleBack()) return;
        super.onBackPressed();
    }

    @Override
    protected void onActivityResult(int requestCode, int resultCode, Intent data) {
        super.onActivityResult(requestCode, resultCode, data);
        if (resultCode != RESULT_OK || data == null || data.getData() == null) return;
        Uri uri = data.getData();
        try {
            if (requestCode == REQ_IMPORT_LIB) {
                String text = readText(uri);
                String msg;
                String trimmed = text == null ? "" : text.trim();
                if (trimmed.startsWith("{") || trimmed.startsWith("[")) msg = game.importJsonPack(trimmed);
                else msg = game.importBatchCore(text);
                toast(msg);
            } else if (requestCode == REQ_EXPORT_LIB || requestCode == REQ_EXPORT_SAVE) {
                writeText(uri, pendingExportContent == null ? "" : pendingExportContent);
                toast("导出成功");
            } else if (requestCode == REQ_IMPORT_SAVE) {
                String text = readText(uri);
                String msg = game.importSaveJson(text);
                toast(msg);
            }
            game.invalidate();
        } catch (Throwable ex) {
            toast("操作失败：" + ex.getMessage());
        }
    }

    private String readText(Uri uri) throws Exception {
        InputStream in = getContentResolver().openInputStream(uri);
        if (in == null) throw new Exception("无法读取文件");
        BufferedReader br = new BufferedReader(new InputStreamReader(in, "UTF-8"));
        StringBuilder sb = new StringBuilder();
        String line;
        while ((line = br.readLine()) != null) sb.append(line).append('\n');
        br.close();
        return sb.toString();
    }

    private void writeText(Uri uri, String text) throws Exception {
        OutputStream out = getContentResolver().openOutputStream(uri);
        if (out == null) throw new Exception("无法写入文件");
        out.write(text.getBytes("UTF-8"));
        out.flush();
        out.close();
    }

    private void toast(String s) {
        Toast.makeText(this, s, Toast.LENGTH_LONG).show();
    }

    private EditText makeEdit(String hint, String value, int inputType) {
        EditText et = new EditText(this);
        et.setHint(hint);
        et.setText(value == null ? "" : value);
        et.setInputType(inputType);
        et.setTextSize(15);
        return et;
    }

    public void showAddWordDialog(final GameView v) {
        LinearLayout ll = new LinearLayout(this);
        ll.setOrientation(LinearLayout.VERTICAL);
        int pad = (int) (14 * getResources().getDisplayMetrics().density);
        ll.setPadding(pad, pad, pad, pad);

        final EditText etTerm = makeEdit("规范词（2-12字）", "", InputType.TYPE_CLASS_TEXT);
        final EditText etDef = makeEdit("释义", "", InputType.TYPE_CLASS_TEXT | InputType.TYPE_TEXT_FLAG_MULTI_LINE);
        final EditText etScene = makeEdit("适用场景（选填）", "概括题、对策题、大作文", InputType.TYPE_CLASS_TEXT);
        final EditText etDomain = makeEdit("主题域（选填）", "综合", InputType.TYPE_CLASS_TEXT);
        final EditText etExample = makeEdit("例句/材料（选填）", "", InputType.TYPE_CLASS_TEXT);
        ll.addView(etTerm);
        ll.addView(etDef);
        ll.addView(etScene);
        ll.addView(etDomain);
        ll.addView(etExample);

        ScrollView sv = new ScrollView(this);
        sv.addView(ll, new ViewGroup.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT));

        AlertDialog.Builder b = new AlertDialog.Builder(this);
        b.setTitle("添加自定义词");
        b.setView(sv);
        dialogMode = 1;
        dialogFields = new EditText[] { etTerm, etDef, etScene, etDomain, etExample };
        b.setPositiveButton("添加", this);
        b.setNegativeButton("取消", null);
        b.show();
    }

    public void showBatchDialog(final GameView v) {
        final EditText et = makeEdit("每行：规范词|释义|适用场景|主题域|例句", "", InputType.TYPE_CLASS_TEXT | InputType.TYPE_TEXT_FLAG_MULTI_LINE);
        et.setMinLines(6);
        et.setGravity(Gravity.TOP | Gravity.START);
        LinearLayout ll = new LinearLayout(this);
        ll.setOrientation(LinearLayout.VERTICAL);
        int pad = (int) (14 * getResources().getDisplayMetrics().density);
        ll.setPadding(pad, pad, pad, pad);
        ll.addView(et, new ViewGroup.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT));
        ScrollView sv = new ScrollView(this);
        sv.addView(ll);

        AlertDialog.Builder b = new AlertDialog.Builder(this);
        b.setTitle("批量粘贴导入");
        b.setView(sv);
        dialogMode = 2;
        dialogFields = new EditText[] { et };
        b.setPositiveButton("导入", this);
        b.setNegativeButton("取消", null);
        b.show();
    }

    public void showSearchDialog(final GameView v) {
        final EditText et = makeEdit("输入规范词关键词", v.getSearch(), InputType.TYPE_CLASS_TEXT);
        LinearLayout ll = new LinearLayout(this);
        ll.setOrientation(LinearLayout.VERTICAL);
        int pad = (int) (14 * getResources().getDisplayMetrics().density);
        ll.setPadding(pad, pad, pad, pad);
        ll.addView(et);

        AlertDialog.Builder b = new AlertDialog.Builder(this);
        b.setTitle("搜索词卡");
        b.setView(ll);
        dialogMode = 3;
        dialogFields = new EditText[] { et };
        b.setPositiveButton("搜索", this);
        b.setNeutralButton("清除", this);
        b.setNegativeButton("取消", null);
        b.show();
    }

    public void pickLibraryFile() {
        Intent i = new Intent(Intent.ACTION_OPEN_DOCUMENT);
        i.addCategory(Intent.CATEGORY_OPENABLE);
        i.setType("*/*");
        startActivityForResult(i, REQ_IMPORT_LIB);
    }

    public void exportLibraryFile(String content) {
        pendingExportContent = content;
        Intent i = new Intent(Intent.ACTION_CREATE_DOCUMENT);
        i.addCategory(Intent.CATEGORY_OPENABLE);
        i.setType("application/json");
        i.putExtra(Intent.EXTRA_TITLE, "我的规范词词库包.json");
        startActivityForResult(i, REQ_EXPORT_LIB);
    }

    public void exportSaveFile(String content) {
        pendingExportContent = content;
        Intent i = new Intent(Intent.ACTION_CREATE_DOCUMENT);
        i.addCategory(Intent.CATEGORY_OPENABLE);
        i.setType("application/json");
        String day = new SimpleDateFormat("yyyy-MM-dd", Locale.US).format(new Date());
        i.putExtra(Intent.EXTRA_TITLE, "规范词抽卡存档-" + day + ".json");
        startActivityForResult(i, REQ_EXPORT_SAVE);
    }

    public void pickSaveFile() {
        Intent i = new Intent(Intent.ACTION_OPEN_DOCUMENT);
        i.addCategory(Intent.CATEGORY_OPENABLE);
        i.setType("*/*");
        startActivityForResult(i, REQ_IMPORT_SAVE);
    }
}
