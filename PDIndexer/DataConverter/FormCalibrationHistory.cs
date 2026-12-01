using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using L = Crystallography.Localization;

namespace PDIndexer;

/// <summary>261201Cl 追加: 較正履歴ファイルから、nxs の検出器の係数を選ぶ画面 (利用者の要望)。OK を押すまで、元の画面の値は変わらない</summary>
public partial class FormCalibrationHistory : FormBase
{
    private readonly int[] channels, required;
    private List<CalibrationHistory.Block> blocks = [];
    private readonly string initialHeading;

    /// <summary>読んだファイルのパス (読めなかったときも、次に開く場所として残す)</summary>
    internal string FilePath => textBoxPath.Text;
    internal string Heading => comboBoxHeading.SelectedItem as string ?? "";
    /// <summary>選んだ見出しの係数 (検出器の番号から [a0, a1, a2] (eV))</summary>
    internal IReadOnlyDictionary<int, double[]> Coefficients => comboBoxHeading.SelectedIndex >= 0 ? blocks[comboBoxHeading.SelectedIndex].Coefficients : new SortedDictionary<int, double[]>();

    public FormCalibrationHistory() : this("", "", [], []) { }

    /// <param name="path">前に開いたファイル</param>
    /// <param name="heading">前に選んだ見出し</param>
    /// <param name="channels">測定のファイルにある検出器の番号</param>
    /// <param name="required">そのうち、読み込むもの (係数が揃わないと OK を押せない)</param>
    internal FormCalibrationHistory(string path, string heading, int[] channels, int[] required)
    {
        (this.channels, this.required, initialHeading) = (channels, required, heading);
        InitializeComponent();
        HelpPage = "2-pattern-profiles";
        Text = Title;
        buttonOpen.Text = L.Loc(en: "Open…", ja: "開く…", de: "Öffnen…", fr: "Ouvrir…", es: "Abrir…", pt: "Abrir…", it: "Apri…", ru: "Открыть…", zhHans: "打开…", zhHant: "開啟…", ko: "열기…");
        labelHeading.Text = L.Loc(en: "Entry", ja: "見出し", de: "Eintrag", fr: "Entrée", es: "Entrada", pt: "Entrada", it: "Voce", ru: "Запись", zhHans: "条目", zhHant: "項目", ko: "항목");
        buttonCancel.Text = L.Loc(en: "Cancel", ja: "キャンセル", de: "Abbrechen", fr: "Annuler", es: "Cancelar", pt: "Cancelar", it: "Annulla", ru: "Отмена", zhHans: "取消", zhHant: "取消", ko: "취소");
        Read(path);
    }

    internal static string Title => L.Loc(en: "Calibration history…", ja: "較正履歴…", de: "Kalibrierverlauf…", fr: "Historique d’étalonnage…", es: "Historial de calibración…", pt: "Histórico de calibração…",
        it: "Cronologia calibrazioni…", ru: "История калибровок…", zhHans: "校准历史…", zhHant: "校正歷程…", ko: "교정 이력…");

    private void buttonOpen_Click(object sender, EventArgs e)
    {
        using var dlg = new OpenFileDialog { Filter = "*.txt|*.txt|*.*|*.*" };
        if (File.Exists(FilePath))
            (dlg.InitialDirectory, dlg.FileName) = (Path.GetDirectoryName(FilePath), Path.GetFileName(FilePath));
        if (dlg.ShowDialog(this) == DialogResult.OK) Read(dlg.FileName);
    }

    /// <summary>ファイルを読み、書かれた順に見出しを並べる。前に選んだ見出しがあればそれを、無ければ先頭 (一番新しいもの) を選ぶ</summary>
    internal void Read(string path)
    {
        textBoxPath.Text = path;
        blocks = [];
        string error = "";
        if (path != "")
            try { blocks = CalibrationHistory.Parse(File.ReadAllBytes(path)); }
            catch (FormatException ex)
            {
                error = L.Loc(en: "Invalid line", ja: "不正な行", de: "Ungültige Zeile", fr: "Ligne non valide", es: "Línea no válida", pt: "Linha inválida", it: "Riga non valida", ru: "Ошибка в строке",
                    zhHans: "无效的行", zhHant: "無效的行", ko: "잘못된 행") + "  " + ex.Message;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                error = L.Loc(en: "Cannot read file", ja: "ファイルを読めません", de: "Datei nicht lesbar", fr: "Fichier illisible", es: "No se puede leer el archivo", pt: "Não foi possível ler o arquivo",
                    it: "File illeggibile", ru: "Не удалось прочитать файл", zhHans: "无法读取文件", zhHant: "無法讀取檔案", ko: "파일을 읽을 수 없습니다") + "  " + ex.Message;
            }
        comboBoxHeading.Items.Clear();
        comboBoxHeading.Items.AddRange([.. blocks.Select(b => b.Heading)]);
        comboBoxHeading.SelectedIndex = blocks.Count == 0 ? -1 : Math.Max(0, blocks.FindIndex(b => b.Heading == initialHeading));
        if (blocks.Count == 0) ShowBlock(error);
    }

    private void comboBoxHeading_SelectedIndexChanged(object sender, EventArgs e) => ShowBlock("");

    private void ShowBlock(string error)
    {
        dataGridView.Rows.Clear();
        foreach (var (channel, c) in Coefficients)
        {
            var row = dataGridView.Rows[dataGridView.Rows.Add($"d{channel + 1} (ch{channel:00})", c[0], c[1], c[2])];
            if (!channels.Contains(channel)) row.DefaultCellStyle.ForeColor = SystemColors.GrayText; // 測定のファイルに無い検出器
        }
        dataGridView.ClearSelection();
        var missing = required.Where(c => !Coefficients.ContainsKey(c)).ToArray();
        buttonOK.Enabled = blocks.Count > 0 && missing.Length == 0;
        string list(IEnumerable<int> c) => string.Join(", ", c.Select(n => $"ch{n:00}"));
        labelStatus.ForeColor = error != "" || missing.Length > 0 && blocks.Count > 0 ? Color.Firebrick : SystemColors.ControlText;
        labelStatus.Text = error != "" ? error : blocks.Count == 0 ? "" : string.Format(L.Loc(en: "Data {0} · History {1}", ja: "測定 {0}・履歴 {1}", de: "Messung {0} · Verlauf {1}", fr: "Mesure {0} · Historique {1}",
            es: "Medición {0} · Historial {1}", pt: "Medição {0} · Histórico {1}", it: "Misura {0} · Cronologia {1}", ru: "Измерение {0} · История {1}", zhHans: "测量 {0} · 历史 {1}", zhHant: "量測 {0} · 歷程 {1}", ko: "측정 {0} · 이력 {1}"),
            list(required), list(Coefficients.Keys));
    }
}
