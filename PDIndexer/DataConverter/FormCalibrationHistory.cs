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
    private readonly Dictionary<int, int> numbers;
    private bool filling;

    /// <summary>読んだファイルのパス (読めなかったときも、次に開く場所として残す)</summary>
    internal string FilePath => textBoxPath.Text;
    internal string Heading => comboBoxHeading.SelectedItem as string ?? "";
    private CalibrationHistory.Block Block => comboBoxHeading.SelectedIndex >= 0 ? blocks[comboBoxHeading.SelectedIndex] : null;
    /// <summary>検出器の番号 (channelNN) と、履歴での番号 (dN の N) の対応</summary>
    internal IReadOnlyDictionary<int, int> Numbers => numbers;
    /// <summary>選んだ見出しの係数 (検出器の番号 (channelNN) から [a0, a1, a2] (eV))。対応する dN が無いものは含まない</summary>
    internal IReadOnlyDictionary<int, double[]> Coefficients
        => channels.Where(c => Block?.Coefficients.ContainsKey(numbers[c]) == true).ToDictionary(c => c, c => Block.Coefficients[numbers[c]]);

    public FormCalibrationHistory() : this("", "", [], []) { }

    /// <param name="path">前に開いたファイル</param>
    /// <param name="heading">前に選んだ見出し</param>
    /// <param name="channels">測定のファイルにある検出器の番号</param>
    /// <param name="required">そのうち、読み込むもの (係数が揃わないと OK を押せない)</param>
    /// <param name="numbers">前に選んだ、検出器の番号と履歴での番号の対応</param>
    internal FormCalibrationHistory(string path, string heading, int[] channels, int[] required, IReadOnlyDictionary<int, int> numbers = null)
    {
        (this.channels, this.required, initialHeading) = (channels, required, heading);
        this.numbers = channels.ToDictionary(c => c, c => numbers != null && numbers.TryGetValue(c, out var n) && n > 0 ? n : CalibrationHistory.DefaultNumber(c));
        InitializeComponent();
        HelpPage = "2-pattern-profiles";
        Text = Title;
        buttonOpen.Text = L.Loc(en: "Open…", ja: "開く…", de: "Öffnen…", fr: "Ouvrir…", es: "Abrir…", pt: "Abrir…", it: "Apri…", ru: "Открыть…", zhHans: "打开…", zhHant: "開啟…", ko: "열기…");
        labelHeading.Text = L.Loc(en: "Entry", ja: "見出し", de: "Eintrag", fr: "Entrée", es: "Entrada", pt: "Entrada", it: "Voce", ru: "Запись", zhHans: "条目", zhHant: "項目", ko: "항목");
        buttonCancel.Text = L.Loc(en: "Cancel", ja: "キャンセル", de: "Abbrechen", fr: "Annuler", es: "Cancelar", pt: "Cancelar", it: "Annulla", ru: "Отмена", zhHans: "取消", zhHant: "取消", ko: "취소");
        ColumnChannel.HeaderText = L.Loc(en: "Data", ja: "測定", de: "Messung", fr: "Mesure", es: "Medición", pt: "Medição", it: "Misura", ru: "Измерение", zhHans: "测量", zhHant: "量測", ko: "측정");
        ColumnHistory.HeaderText = L.Loc(en: "History", ja: "履歴", de: "Verlauf", fr: "Historique", es: "Historial", pt: "Histórico", it: "Cronologia", ru: "История", zhHans: "历史", zhHant: "歷程", ko: "이력");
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

    /// <summary>測定の検出器ごとに、対応する履歴の検出器 (dN) と、その係数を並べる</summary>
    private void ShowBlock(string error)
    {
        filling = true;
        dataGridView.Rows.Clear();
        ColumnHistory.Items.Clear();
        ColumnHistory.Items.Add("");
        foreach (var n in Block?.Coefficients.Keys ?? Enumerable.Empty<int>())
            ColumnHistory.Items.Add($"d{n}");
        if (Block != null)
            foreach (var channel in channels)
            {
                var row = dataGridView.Rows[dataGridView.Rows.Add($"ch{channel:00}", Block.Coefficients.ContainsKey(numbers[channel]) ? $"d{numbers[channel]}" : "")];
                if (!required.Contains(channel)) row.DefaultCellStyle.ForeColor = SystemColors.GrayText; // 読み込まない検出器
            }
        filling = false;
        ShowCoefficients(error);
    }

    /// <summary>係数の欄と状態の表示を、いまの対応に合わせる</summary>
    private void ShowCoefficients(string error)
    {
        var coefficients = Coefficients;
        for (int i = 0; i < dataGridView.Rows.Count; i++)
            for (int k = 0; k < 3; k++)
                dataGridView.Rows[i].Cells[2 + k].Value = coefficients.TryGetValue(channels[i], out var c) ? c[k] : null;
        var missing = required.Any(c => !coefficients.ContainsKey(c));
        var twice = coefficients.Keys.GroupBy(c => numbers[c]).Any(g => g.Count() > 1); // 2 つの検出器に同じ係数を入れない
        buttonOK.Enabled = Block != null && !missing && !twice;
        string list(IEnumerable<string> names) => string.Join(", ", names);
        labelStatus.ForeColor = error != "" || Block != null && (missing || twice) ? Color.Firebrick : SystemColors.ControlText;
        labelStatus.Text = error != "" ? error : Block == null ? "" : twice
            ? L.Loc(en: "The same detector of the history is selected twice.", ja: "履歴の同じ検出器が、2 か所で選ばれています。", de: "Derselbe Detektor des Verlaufs ist zweimal ausgewählt.", fr: "Le même détecteur de l’historique est sélectionné deux fois.",
                es: "El mismo detector del historial está seleccionado dos veces.", pt: "O mesmo detector do histórico está selecionado duas vezes.", it: "Lo stesso rivelatore della cronologia è selezionato due volte.",
                ru: "Один и тот же детектор истории выбран дважды.", zhHans: "历史中的同一探测器被选择了两次。", zhHant: "歷程中的同一偵測器被選取了兩次。", ko: "이력의 같은 검출기가 두 번 선택되었습니다.")
            : string.Format(L.Loc(en: "Data {0} · History {1}", ja: "測定 {0}・履歴 {1}", de: "Messung {0} · Verlauf {1}", fr: "Mesure {0} · Historique {1}",
                es: "Medición {0} · Historial {1}", pt: "Medição {0} · Histórico {1}", it: "Misura {0} · Cronologia {1}", ru: "Измерение {0} · История {1}", zhHans: "测量 {0} · 历史 {1}", zhHant: "量測 {0} · 歷程 {1}", ko: "측정 {0} · 이력 {1}"),
                list(required.Select(c => $"ch{c:00}")), list(Block.Coefficients.Keys.Select(n => $"d{n}")));
    }

    private void dataGridView_CurrentCellDirtyStateChanged(object sender, EventArgs e)
    {
        if (dataGridView.IsCurrentCellDirty) dataGridView.CommitEdit(DataGridViewDataErrorContexts.Commit); // 選んだらすぐ反映する
    }

    private void dataGridView_CellValueChanged(object sender, DataGridViewCellEventArgs e)
    {
        if (filling || e.RowIndex < 0 || e.ColumnIndex != ColumnHistory.Index) return;
        numbers[channels[e.RowIndex]] = dataGridView.Rows[e.RowIndex].Cells[e.ColumnIndex].Value is string { Length: > 1 } t ? int.Parse(t[1..]) : 0;
        ShowCoefficients("");
    }
}
