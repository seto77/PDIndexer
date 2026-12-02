using System;
using System.Linq; // 261201Cl 追加
using System.ComponentModel;
using System.Collections.Generic; // 261201Cl
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Crystallography;
using System.Reflection;

namespace PDIndexer;

public partial class FormProfileSetting : FormBase //260604Cl Form→FormBase (F1ヘルプ対応)
{
    #region プロパティ、フィールド
    public double TwoThetaOffsetCoeff0 { set => numericBoxTwhoThetaOffsetCoeff0.Value = value; get => numericBoxTwhoThetaOffsetCoeff0.Value; }
    public double TwoThetaOffsetCoeff1 { set => numericBoxTwhoThetaOffsetCoeff1.Value = value; get => numericBoxTwhoThetaOffsetCoeff1.Value; }
    public double TwoThetaOffsetCoeff2 { set => numericBoxTwhoThetaOffsetCoeff2.Value = value; get => numericBoxTwhoThetaOffsetCoeff2.Value; }

    public int SelectedMaskIndex
    {
        set
        {
            if (listBoxMaskRanges.Items.Count > value && listBoxMaskRanges.SelectedIndex != value)
                listBoxMaskRanges.SelectedIndex = value;
        }
        get => listBoxMaskRanges.SelectedIndex;
    }

    public FormMain formMain;
    #endregion

    public FormProfileSetting()
    {
        InitializeComponent();
        HelpPage = "4-profile-parameter"; //260604Cl 追加: F1で該当オンラインマニュアルを開く
        bindingSourceProfile.CurrentChanged += bindingSource_CurrentChanged; //260317Cl new EventHandler() → メソッドグループ
        typeof(DataGridView).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(dataGridViewProfile, true, null);

    }
    private void FormProfileSetting_FormClosing(object sender, FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.FormOwnerClosing) return; // 261201Cl 追加: 主画面が閉じるときは主画面に任せる (終了を取り消したときに、この画面だけ隠れないように)
        e.Cancel = true;
        formMain.checkBoxProfileParameter.Checked = false;
    }


    //プロファイル削除ボタンが押されたとき
    private void buttonDeleteProfile_Click(object sender, EventArgs e)
    {
        if (bindingSourceProfile.Position >= 0)
        {
            // 261201Cl 追加: 背景として参照されているものを消すと、参照している側の背景の差し引きがオフになるので、先に確かめる
            var referrers = LinearProfiles.Referrers(dataSetProfile.DataTableProfile.Items, formMain.CurrentProfile);
            if (referrers.Count > 0 && MessageBox.Show(this, Crystallography.Localization.Loc(
                en: $"{formMain.CurrentProfile.Name} is used as the background of: {string.Join(", ", referrers.Take(5).Select(d => d.Name))}\r\nIf it is deleted, their background subtraction will be turned off. Delete it?",
                ja: $"{formMain.CurrentProfile.Name} は、次の測定の背景に使われています: {string.Join(", ", referrers.Take(5).Select(d => d.Name))}\r\n削除すると、それらの背景の差し引きはオフになります。削除しますか?",
                de: $"{formMain.CurrentProfile.Name} wird als Untergrund verwendet von: {string.Join(", ", referrers.Take(5).Select(d => d.Name))}\r\nBeim Löschen wird deren Untergrundabzug ausgeschaltet. Löschen?", fr: $"{formMain.CurrentProfile.Name} est utilisé comme fond de : {string.Join(", ", referrers.Take(5).Select(d => d.Name))}\r\nS'il est supprimé, leur soustraction du fond sera désactivée. Le supprimer ?", es: $"{formMain.CurrentProfile.Name} se usa como fondo de: {string.Join(", ", referrers.Take(5).Select(d => d.Name))}\r\nSi se elimina, se desactivará la sustracción del fondo de esos perfiles. ¿Eliminarlo?",
                pt: $"{formMain.CurrentProfile.Name} é usado como fundo de: {string.Join(", ", referrers.Take(5).Select(d => d.Name))}\r\nSe for excluído, a subtração de fundo deles será desativada. Excluir?", it: $"{formMain.CurrentProfile.Name} è usato come fondo di: {string.Join(", ", referrers.Take(5).Select(d => d.Name))}\r\nSe viene eliminato, la sottrazione del fondo di questi profili verrà disattivata. Eliminarlo?", ru: $"{formMain.CurrentProfile.Name} используется как фон для: {string.Join(", ", referrers.Take(5).Select(d => d.Name))}\r\nПри удалении вычитание фона у них будет отключено. Удалить?",
                zhHans: $"{formMain.CurrentProfile.Name} 被用作以下谱图的背景: {string.Join(", ", referrers.Take(5).Select(d => d.Name))}\r\n删除后，它们的背景扣除将被关闭。是否删除？", zhHant: $"{formMain.CurrentProfile.Name} 被用作以下譜圖的背景: {string.Join(", ", referrers.Take(5).Select(d => d.Name))}\r\n刪除後，它們的背景扣除將被關閉。是否刪除？", ko: $"{formMain.CurrentProfile.Name}은(는) 다음 프로파일의 배경으로 사용되고 있습니다: {string.Join(", ", referrers.Take(5).Select(d => d.Name))}\r\n삭제하면 이들의 배경 빼기가 꺼집니다. 삭제하시겠습니까?"),
                PdiText.TitleWarning, MessageBoxButtons.OKCancel, MessageBoxIcon.Warning) != DialogResult.OK) return;
            DeleteProfiles(bindingSourceProfile.Position);
        }
    }
    public void DeleteProfiles(int n)
    {
        if (n >= 0 && n < bindingSourceProfile.Count)
        {
            // 261201Cl 追加: 消すものを背景に参照しているものは、差し引きをオフにする (残すと、軸や縦軸を替えた後も、最後の軸の値を引き続けた)
            var referrers = LinearProfiles.Referrers(dataSetProfile.DataTableProfile.Items, dataSetProfile.DataTableProfile.Items[n]);
            skipEvent = true;
            dataSetProfile.DataTableProfile.Rows.RemoveAt(n);
            foreach (var d in referrers)
            {
                (d.SubtractBackground, d.BackgroundReferrenceProfile) = (false, null);
                d.SetConvertedProfile(formMain.HorizontalAxisProperty);
                UpdateDependents(d);
            }
            if (referrers.Count > 0)
                formMain.ShowStatus(Crystallography.Localization.Loc(
                    en: $"The background subtraction was turned off: {string.Join(", ", referrers.Take(5).Select(d => d.Name))}",
                    ja: $"背景の差し引きをオフにしました: {string.Join(", ", referrers.Take(5).Select(d => d.Name))}",
                    de: $"Der Untergrundabzug wurde ausgeschaltet: {string.Join(", ", referrers.Take(5).Select(d => d.Name))}", fr: $"La soustraction du fond a été désactivée : {string.Join(", ", referrers.Take(5).Select(d => d.Name))}", es: $"Se desactivó la sustracción del fondo: {string.Join(", ", referrers.Take(5).Select(d => d.Name))}",
                    pt: $"A subtração de fundo foi desativada: {string.Join(", ", referrers.Take(5).Select(d => d.Name))}", it: $"La sottrazione del fondo è stata disattivata: {string.Join(", ", referrers.Take(5).Select(d => d.Name))}", ru: $"Вычитание фона отключено: {string.Join(", ", referrers.Take(5).Select(d => d.Name))}",
                    zhHans: $"已关闭背景扣除: {string.Join(", ", referrers.Take(5).Select(d => d.Name))}", zhHant: $"已關閉背景扣除: {string.Join(", ", referrers.Take(5).Select(d => d.Name))}", ko: $"배경 빼기를 껐습니다: {string.Join(", ", referrers.Take(5).Select(d => d.Name))}"));
            //if (dataSet.DataTableProfile.Rows.Count == 1)
            bindingSourceProfile.Position = 0;
            if (n < dataSetProfile.DataTableProfile.Rows.Count)
                bindingSourceProfile.Position = n;
            else if (n - 1 >= 0 && n - 1 < dataSetProfile.DataTableProfile.Rows.Count)
                bindingSourceProfile.Position = n - 1;
            skipEvent = false;
            bindingSource_CurrentChanged(this, EventArgs.Empty); //260712Cl new object()/new EventArgs() → this/EventArgs.Empty
            formMain.SetDrawRangeLimit();
            formMain.Draw();
        }
    }

    private void buttonDeleteAllProfiles_Click(object sender, EventArgs e) => DeleteAllProfiles();
    public void DeleteAllProfiles(bool alert = true)
    {
        if (alert && MessageBox.Show(PdiText.DeleteProfiles, PdiText.TitleWarning, MessageBoxButtons.OKCancel) != DialogResult.OK) return; //260625Cl 多言語化
        bindingSourceProfile.Position = 0;
        //for (int i = 0; i < dataSetProfile.DataTableProfile.Items.Count; i++)
        //    dataSetProfile.DataTableProfile.RemoveItem(i--);
        dataSetProfile.DataTableProfile.Clear();
        formMain.SetDrawRangeLimit();
        formMain.Draw();
    }

    private void checkBoxSmoothing_CheckedChanged(object sender, EventArgs e)
    {
        flowLayoutPanelSmoothing.Visible = checkBoxSmoothing.Checked;
        SetCurrentProfile();
        formMain.SetDrawRangeLimit();
    }
    private void checkBoxBandPassFilter_CheckedChanged(object sender, EventArgs e)
    {
        flowLayoutPanelBandPassFilter.Visible = checkBoxBandPassFilter.Checked;
        if (bindingSourceProfile.Position >= 0)
        {
            var dp = (DiffractionProfile2)((DataRowView)bindingSourceProfile.Current).Row[1];
            // 260712Cl 記法近代化: switch文 → switch式
            var unit = dp.DstProperty.AxisMode switch
            {
                HorizontalAxis.Angle => "°",
                HorizontalAxis.d => "Å",
                HorizontalAxis.EnergyXray => "eV",
                HorizontalAxis.NeutronTOF => "ms",
                _ => ""
            };

            labelLowPath.Text = $"= {1 / numericBoxLowPass.Value:f4} {unit}"; //260712Cl 文字列連結+冗長(double)キャスト → 補間
            labelHighPass.Text = $"= {1 / numericBoxHighPass.Value:f4} {unit}"; //260712Cl 同上
        }

        SetCurrentProfile();
        formMain.SetDrawRangeLimit();
    }

    private void checkBoxMaskingMode_CheckedChanged(object sender, EventArgs e)
    {
        flowLayoutPanelMaskingMode.Visible = checkBoxMaskingMode.Checked;

        if (checkBoxMaskingMode.Checked && checkBoxShowBackgroundProfile.Checked)
            checkBoxShowBackgroundProfile.Checked = false;

        formMain.MaskingMode = checkBoxMaskingMode.Checked;

        SetCurrentProfile();
        formMain.SetDrawRangeLimit();
    }

    private void checkBoxTwoThetaOffset_CheckedChanged(object sender, EventArgs e)
    {
        flowLayoutPanelTwoThetaOffset.Visible = checkBoxTwoThetaOffset.Checked;
        if (!checkBoxTwoThetaOffset.Checked)
            formMain.formTwoThetaCalibration.Visible = false;

        SetCurrentProfile();
        formMain.SetDrawRangeLimit();
    }

    private void checkBoxBackgroundSubtraction_CheckedChanged(object sender, EventArgs e)
    {
        flowLayoutPanelBackgroundSubtraction.Visible = checkBoxBackgroundSubtraction.Checked;
        flowLayoutPanelBackgroundBSpline.Enabled = radioButtonBagkgroundBSpline.Checked;
        flowLayoutPanelBackgroundReferrence.Enabled = radioButtonBackgroundReferrence.Checked;
        formMain.ShowBackgroundProfile = (checkBoxShowBackgroundProfile.Checked && checkBoxBackgroundSubtraction.Checked);
        formMain.BackGroundPointSelectMode = radioButtonBagkgroundBSpline.Checked;

        // 261201Cl 追加: 一覧に無い参照 (pdi2 に保存されていた曲線) は、どの横軸・縦軸の値か分からないので使わない
        if (!skipEvent && checkBoxBackgroundSubtraction.Checked && radioButtonBackgroundReferrence.Checked && formMain.CurrentProfile is { BackgroundReferrenceProfile: not null } current
            && !dataSetProfile.DataTableProfile.Items.Any(d => ReferenceEquals(d.Profile, current.BackgroundReferrenceProfile)) && comboBoxBackgroundReferrence.SelectedIndex < 0)
        {
            formMain.ShowStatus(Crystallography.Localization.Loc(
                en: "The reference background stored in the file is not used, because its axes are not known. Please select the reference profile in the list.",
                ja: "ファイルに保存されていた参照背景は、どの軸の値か分からないので使いません。一覧で参照先を選んでください。",
                de: "Der in der Datei gespeicherte Referenz-Untergrund wird nicht verwendet, da seine Achsen unbekannt sind. Bitte das Referenzprofil in der Liste auswählen.", fr: "Le fond de référence enregistré dans le fichier n'est pas utilisé, car ses axes sont inconnus. Veuillez sélectionner le profil de référence dans la liste.", es: "El fondo de referencia guardado en el archivo no se usa, porque no se conocen sus ejes. Seleccione el perfil de referencia en la lista.",
                pt: "O fundo de referência salvo no arquivo não é usado, pois seus eixos são desconhecidos. Selecione o perfil de referência na lista.", it: "Il fondo di riferimento salvato nel file non viene usato, perché i suoi assi non sono noti. Selezionare il profilo di riferimento nell'elenco.", ru: "Сохранённый в файле опорный фон не используется, так как его оси неизвестны. Выберите опорный профиль в списке.",
                zhHans: "由于不知道其坐标轴，文件中保存的参考背景不会被使用。请在列表中选择参考谱图。", zhHant: "由於不知道其座標軸，檔案中儲存的參考背景不會被使用。請在清單中選擇參考譜圖。", ko: "파일에 저장된 참조 배경은 축을 알 수 없어 사용하지 않습니다. 목록에서 참조 프로파일을 선택하십시오."));
            current.SubtractBackground = false;
            return;
        }

        SetCurrentProfile();
        formMain.SetDrawRangeLimit();
    }
    private void checkBoxShiftHorizontalAxis_CheckedChanged(object sender, EventArgs e)
    {
        numericBoxShiftHorizontalAxis.Enabled = checkBoxShiftHorizontalAxis.Checked;
        SetCurrentProfile();
        formMain.SetDrawRangeLimit();
    }

    private void checkBoxRemoveKalpha2_CheckedChanged(object sender, EventArgs e)
    {
        SetCurrentProfile();
        formMain.SetDrawRangeLimit();
    }

    private void checkBoxNormarizeIntensity_CheckStateChanged(object sender, EventArgs e)
    {
        flowLayoutPanelNormarizeIntensity.Visible = checkBoxNormarizeIntensity.Checked;
        SetCurrentProfile();
        formMain.SetDrawRangeLimit();
    }

    private void buttonAutoDetectBG_Click(object sender, EventArgs e)
    {
        if (bindingSourceProfile.Position >= 0)
        {
            DiffractionProfile2 dp = (DiffractionProfile2)((DataRowView)bindingSourceProfile.Current).Row[1];
            dp.BgPointsNumber = numericBoxBgPointsNumber.ValueInteger;
            dp.getBgPointsAuto();
            dp.SetSmoothingProfile();
            UpdateDependents(dp); // 261201Cl 追加
            formMain.Draw();
        }
    }

    //コメント欄が変更されたとき
    private void textBoxComment_TextChanged(object sender, EventArgs e)
    {
        if (bindingSourceProfile.Position >= 0)
        {
            setCommentOption((DiffractionProfile2)((DataRowView)bindingSourceProfile.Current).Row[1]);
        }
    }

    /// <summary>261201Cl 追加: dp の曲線が変わった後に、dp を背景として参照しているものを作り直し、当てはめの画面が出ていれば当てはめ直す</summary>
    internal void UpdateDependents(DiffractionProfile2 dp)
    {
        foreach (var d in LinearProfiles.Dependents(dataSetProfile.DataTableProfile.Items, dp))
            d.SetConvertedProfile(formMain.HorizontalAxisProperty);
        formMain.formFitting.RefitIfChanged();
    }

    /// <summary>
    /// 現在選択中のプロファイルに対して、マスク、スムース、バンパス、バックグラウンド、ノーマライズ等の処理を行い、再描画する。
    /// </summary>
    public void SetCurrentProfile()
    {
        if (skipEvent) return;
        if (bindingSourceProfile.Position >= 0)
        {
            DiffractionProfile2 dp = (DiffractionProfile2)((DataRowView)bindingSourceProfile.Current).Row[1];
            setTwoThetaOffsetOption(dp);
            setMaskingOption(dp);
            setNormarizeOption(dp);
            setSmoothingOption(dp);
            setBandPassOption(dp);
            setRemoveKalpha2Option(dp);
            setBackgroundOption(dp);
            setShiftOption(dp);
            setCommentOption(dp);

            //formMain.KeepDegreesFor([dp]); // 261201Cl 追加 // 261202Cl 変更前
            dp.SetConvertedProfile(formMain.HorizontalAxisProperty);
            UpdateDependents(dp); // 261201Cl 追加: 背景としてこのプロファイルを参照しているもの (以前は、変える前の背景を引いたまま残った)
            checkBoxRemoveKalpha2.ForeColor = dp.Kalpha2RemovalSkipped ? Color.Red : SystemColors.ControlText; // 261124Cl 追加: この横軸では Kα2 を除去できないことを示す
            formMain.ReportKalpha2RemovalSkipped(); // 261124Cl 追加

            formMain.SetDrawRangeLimit();
            formMain.Draw();
        }
    }
    private void buttonApplyAllProfiles_Click(object sender, EventArgs e)
    {
        for (int i = 0; i < dataSetProfile.DataTableProfile.Rows.Count; i++)
        {
            DiffractionProfile2 dp = (DiffractionProfile2)dataSetProfile.DataTableProfile.Rows[i][1];
            setMaskingOption(dp);
            setNormarizeOption(dp);
            setSmoothingOption(dp);
            setTwoThetaOffsetOption(dp);
            setBandPassOption(dp);
            setShiftOption(dp);
            //dp.SetConvertedProfile(formMain.HorizontalAxisProperty); // 261124Cl 追加: setShiftOption から移した変換 (従来と同じく各プロファイル 1 回) // 261201Cl 変更前
        }
        //formMain.KeepDegreesFor(dataSetProfile.DataTableProfile.Items); // 261201Cl 追加 // 261202Cl 変更前
        foreach (var dp in LinearProfiles.InReferenceOrder(dataSetProfile.DataTableProfile.Items)) // 261201Cl 変更: 背景に参照されているものを先に変換する
            dp.SetConvertedProfile(formMain.HorizontalAxisProperty);
        formMain.formFitting.RefitIfChanged(); // 261201Cl 追加
        formMain.SetDrawRangeLimit();
        formMain.Draw();
    }
    private void setMaskingOption(DiffractionProfile2 dp)
    {
        dp.DoesMaskAndInterpolate = checkBoxMaskingMode.Checked;
        dp.InterpolationOrder = numericBoxInterpolationOrder.ValueInteger;
        dp.InterpolationPoints = numericBoxInterpolationPoints.ValueInteger;
    }
    private void setNormarizeOption(DiffractionProfile2 dp)
    {
        //ノーマライズ関連
        dp.DoesNormarizeIntensity = checkBoxNormarizeIntensity.Checked;
        dp.NormarizeAsAverage = radioButtonNormarizeAverage.Checked;
        dp.NormarizeRangeStart = numericBoxNormarizeRangeLow.Value;
        dp.NormarizeRangeEnd = numericBoxNormarizeRangeHigh.Value;
        dp.NormarizeIntensity = numericBoxNormarizeIntensity.Value;
    }
    private void setSmoothingOption(DiffractionProfile2 dp)
    {
        //smoothing関連
        dp.DoesSmoothing = checkBoxSmoothing.Checked;
        dp.SazitkyGorayM = numericBoxSmoothingSavitzkyAndGolayM.ValueInteger;
        dp.SazitkyGorayN = numericBoxSmoothingSavitzkyAndGolayN.ValueInteger;
    }
    private void setTwoThetaOffsetOption(DiffractionProfile2 dp)
    {
        dp.DoesTwoThetaOffset = checkBoxTwoThetaOffset.Checked;
        dp.TwoThetaOffsetCoeff0 = numericBoxTwhoThetaOffsetCoeff0.Value;
        dp.TwoThetaOffsetCoeff1 = numericBoxTwhoThetaOffsetCoeff1.Value;
        dp.TwoThetaOffsetCoeff2 = numericBoxTwhoThetaOffsetCoeff2.Value;
    }
    private void setRemoveKalpha2Option(DiffractionProfile2 dp)
    {
        dp.DoesRemoveKalpha2 = checkBoxRemoveKalpha2.Checked;
    }
    private void setBandPassOption(DiffractionProfile2 dp)
    {

        //bandpass関連
        dp.DoesBandpassFilter = checkBoxBandPassFilter.Checked;
        dp.DoesHighPath = checkBoxHighPassFilter.Checked;
        dp.DoesLowPath = checkBoxLowPassFilter.Checked;
        dp.HighPathLimit = numericBoxHighPass.Value;
        dp.LowPathLimit = numericBoxLowPass.Value;
    }
    private void setBackgroundOption(DiffractionProfile2 dp)
    {

        //background関連
        dp.BgMode = radioButtonBagkgroundBSpline.Checked ? BackgroundMode.BSplineCurve : BackgroundMode.ReferrenceProfile;
        //if (comboBoxBackgroundReferrence.SelectedIndex >= 0 && comboBoxBackgroundReferrence.SelectedIndex != bindingSourceProfile.Position) // 261201Cl 変更前: どの設定を変えても、そのとき一覧に出ている参照先に書き換わった (pdi2 に保存された参照も失われた)
        //    dp.BackgroundReferrenceProfile = ((DiffractionProfile2)dataSetProfile.DataTableProfile.Rows[comboBoxBackgroundReferrence.SelectedIndex][1]).Profile;
        //else
        //    dp.BackgroundReferrenceProfile = null;
        // 261201Cl 変更: 参照先は、利用者が一覧から選んだとき (comboBoxBackgroundReferrence_SelectionChangeCommitted) と、参照の背景を使うのにまだ無いときだけ入れる
        if (checkBoxBackgroundSubtraction.Checked && dp.BgMode == BackgroundMode.ReferrenceProfile && dp.BackgroundReferrenceProfile == null)
            setBackgroundReferrence(dp);
        dp.SubtractBackground = checkBoxBackgroundSubtraction.Checked
            && (dp.BgMode != BackgroundMode.ReferrenceProfile || dp.BackgroundReferrenceProfile == null
                || dataSetProfile.DataTableProfile.Items.Any(d => ReferenceEquals(d.Profile, dp.BackgroundReferrenceProfile))); // 261201Cl 条件を追加: 一覧に無い参照は引かない
        dp.BackgroundReferrenceScale = numericBoxBackgroundReferrenceScale.Value;
        // 261201Cl 追加: 参照が循環するとき (参照先の背景が、直接または間接に、このプロファイルを参照している) は引かない
        if (LinearProfiles.LoopedBy(dataSetProfile.DataTableProfile.Items, dp) is { } looped)
        {
            dp.SubtractBackground = false;
            var skip = skipEvent;
            skipEvent = true;
            checkBoxBackgroundSubtraction.Checked = false;
            skipEvent = skip;
            formMain.ShowStatus(Crystallography.Localization.Loc(
                en: $"The background was not subtracted, because the background of {looped.Name} refers to {dp.Name}. Please select another reference.",
                ja: $"{looped.Name} の背景が {dp.Name} を参照しているので、背景を引きません。別の参照先を選んでください。",
                de: $"Der Untergrund wurde nicht abgezogen, da der Untergrund von {looped.Name} auf {dp.Name} verweist. Bitte eine andere Referenz wählen.", fr: $"Le fond n'a pas été soustrait, car le fond de {looped.Name} renvoie à {dp.Name}. Veuillez choisir une autre référence.", es: $"No se restó el fondo, porque el fondo de {looped.Name} hace referencia a {dp.Name}. Seleccione otra referencia.",
                pt: $"O fundo não foi subtraído, porque o fundo de {looped.Name} se refere a {dp.Name}. Selecione outra referência.", it: $"Il fondo non è stato sottratto, perché il fondo di {looped.Name} rimanda a {dp.Name}. Selezionare un altro riferimento.", ru: $"Фон не вычтен, так как фон {looped.Name} ссылается на {dp.Name}. Выберите другой опорный профиль.",
                zhHans: $"由于 {looped.Name} 的背景参照了 {dp.Name}，因此未扣除背景。请选择其他参考。", zhHant: $"由於 {looped.Name} 的背景參照了 {dp.Name}，因此未扣除背景。請選擇其他參考。", ko: $"{looped.Name}의 배경이 {dp.Name}을(를) 참조하므로 배경을 빼지 않았습니다. 다른 참조를 선택하십시오."));
        }
    }

    /// <summary>261201Cl 追加: 一覧で選ばれているプロファイルを、背景の参照先にする (自分自身は参照にしない)</summary>
    //private void setBackgroundReferrence(DiffractionProfile2 dp) // 261202Cl 変更前
    //    => dp.BackgroundReferrenceProfile = comboBoxBackgroundReferrence.SelectedIndex >= 0 && comboBoxBackgroundReferrence.SelectedIndex != bindingSourceProfile.Position
    //        ? ((DiffractionProfile2)dataSetProfile.DataTableProfile.Rows[comboBoxBackgroundReferrence.SelectedIndex][1]).Profile : null;
    // 261202Cl 変更: 参照先は同じ種類 (Radial どうし・同心円積分どうし) に限る。違う種類だと、χ の位置で 2θ・d の曲線を (またはその逆を) 引いていた
    private void setBackgroundReferrence(DiffractionProfile2 dp)
        => dp.BackgroundReferrenceProfile = comboBoxBackgroundReferrence.SelectedIndex >= 0 && comboBoxBackgroundReferrence.SelectedIndex != bindingSourceProfile.Position
            && (DiffractionProfile2)dataSetProfile.DataTableProfile.Rows[comboBoxBackgroundReferrence.SelectedIndex][1] is { } r && r.Mode == dp.Mode
            ? r.Profile : null;

    /// <summary>261201Cl 追加: 利用者が参照先を選んだとき</summary>
    private void comboBoxBackgroundReferrence_SelectionChangeCommitted(object sender, EventArgs e)
    {
        if (skipEvent || bindingSourceProfile.Position < 0) return;
        setBackgroundReferrence((DiffractionProfile2)((DataRowView)bindingSourceProfile.Current).Row[1]);
        SetCurrentProfile();
    }
    private void setShiftOption(DiffractionProfile2 dp)
    {
        //shift関連
        dp.IsShiftX = checkBoxShiftHorizontalAxis.Checked;
        dp.ShiftX = numericBoxShiftHorizontalAxis.Value;

        //dp.SetConvertedProfile(formMain.HorizontalAxisProperty); // 261124Cl 削除: 呼び出し元 (SetCurrentProfile) がこの直後にもう一度変換しており、全点の変換が 2 回走っていた。変換は呼び出し元で 1 回行う
    }

    private void setCommentOption(DiffractionProfile2 dp) => dp.Comment = textBoxComment.Text;

    private void buttonSetDefaultProfile_Click(object sender, EventArgs e)
    {
        //smoothingをするかどうか
        formMain.defaultDP.DoesSmoothing = checkBoxSmoothing.Checked;
        //SavitkyGolayをするかどうか
        formMain.defaultDP.SazitkyGorayM = numericBoxSmoothingSavitzkyAndGolayM.ValueInteger;
        formMain.defaultDP.SazitkyGorayN = numericBoxSmoothingSavitzkyAndGolayN.ValueInteger;
        //background減算をするかどうか
        formMain.defaultDP.SubtractBackground = checkBoxBackgroundSubtraction.Checked;
        formMain.defaultDP.BgPointsNumber = numericBoxBgPointsNumber.ValueInteger;
    }


    #region 261201Cl 変更前 (1 行ずつ)
    //private void buttonUpper_Click(object sender, EventArgs e)
    //{
    //    int n = bindingSourceProfile.Position;
    //    if (n < 1) return;
    //    dataSetProfile.DataTableProfile.MoveItem(n, n - 1);
    //    bindingSourceProfile.Position = n - 1;
    //}

    //private void buttonLower_Click(object sender, EventArgs e)
    //{
    //    int n = bindingSourceProfile.Position;
    //    if (n < 0 || n >= dataSetProfile.DataTableProfile.Items.Count - 1) return;
    //    dataSetProfile.DataTableProfile.MoveItem(n, n + 1);
    //    bindingSourceProfile.Position = n + 1;

    //}
    #endregion

    private void buttonUpper_Click(object sender, EventArgs e) => MoveSelectedProfiles(-1);
    private void buttonLower_Click(object sender, EventArgs e) => MoveSelectedProfiles(1);

    /// <summary>261201Cl 追加: 一覧で選んでいるプロファイル (複数可。Ctrl・Shift で選ぶ) を、まとめて 1 つ上 (-1) か下 (1) に動かす。続いて選んだものは 1 かたまりで動き、端に着いたかたまりだけが止まる。
    /// 行の中身 (チェック・プロファイル・色) の実体を運ぶので、背景の参照は変わらない</summary>
    internal void MoveSelectedProfiles(int direction)
    {
        var table = dataSetProfile.DataTableProfile;
        if (bindingSourceProfile.Position < 0 || formMain.formSequentialAnalysis is { Running: true }) return;
        var selected = dataGridViewProfile.SelectedRows.Cast<DataGridViewRow>().Select(r => ((DataRowView)r.DataBoundItem).Row[1]).Append(formMain.CurrentProfile).ToHashSet(ReferenceEqualityComparer.Instance);
        if (dataGridViewProfile.SelectedRows.Count == 0) selected = new HashSet<object>(ReferenceEqualityComparer.Instance) { formMain.CurrentProfile };
        else if (!dataGridViewProfile.SelectedRows.Cast<DataGridViewRow>().Any(r => ReferenceEquals(((DataRowView)r.DataBoundItem).Row[1], formMain.CurrentProfile))) selected.Remove(formMain.CurrentProfile); // Ctrl+クリックで外した現在の行は動かさない

        var items = table.Rows.Cast<DataRow>().Select(r => r.ItemArray).ToArray();
        var order = Enumerable.Range(0, items.Length).ToArray();
        bool isSelected(int k) => selected.Contains(items[order[k]][1]);
        if (direction < 0)
        {
            for (int k = 1; k < order.Length; k++)
                if (isSelected(k) && !isSelected(k - 1))
                    (order[k - 1], order[k]) = (order[k], order[k - 1]);
        }
        else
            for (int k = order.Length - 2; k >= 0; k--)
                if (isSelected(k) && !isSelected(k + 1))
                    (order[k + 1], order[k]) = (order[k], order[k + 1]);
        if (order.SequenceEqual(Enumerable.Range(0, items.Length))) return;

        var current = formMain.CurrentProfile;
        object[] left = [.. listBoxTwoProfiles1.SelectedIndices.Cast<int>().Select(k => items[k][1])], right = [.. listBoxTwoProfiles2.SelectedIndices.Cast<int>().Select(k => items[k][1])]; // 演算の欄で選んでいるもの
        skipEvent = true;
        bindingSourceProfile.RaiseListChangedEvents = false;
        try
        {
            for (int k = 0; k < order.Length; k++)
                if (order[k] != k)
                    for (int c = 0; c < items[order[k]].Length; c++)
                        table.Rows[k][c] = items[order[k]][c];
        }
        finally { bindingSourceProfile.RaiseListChangedEvents = true; }
        bindingSourceProfile.ResetBindings(false);
        int indexOf(object dp) => Enumerable.Range(0, table.Rows.Count).First(k => ReferenceEquals(table.Rows[k][1], dp));
        bindingSourceProfile.Position = formMain.SelectedProfileIndex = indexOf(current);
        dataGridViewProfile.ClearSelection();
        foreach (DataGridViewRow r in dataGridViewProfile.Rows)
            r.Selected = selected.Contains(((DataRowView)r.DataBoundItem).Row[1]);
        foreach (var dp in left) listBoxTwoProfiles1.SetSelected(indexOf(dp), true);
        foreach (var dp in right) listBoxTwoProfiles2.SetSelected(indexOf(dp), true);
        skipEvent = false;

        bindingSource_CurrentChanged(this, EventArgs.Empty); // 背景の参照先の欄などを、いまの並びに合わせる
        formMain.SetDrawRangeLimit();
        formMain.Draw();
    }

    /// <summary>261201Cl 追加: 元の横軸の欄に、選んだときに出した値</summary>
    private HorizontalAxisProperty loadedAxis;

    /// <summary>261201Cl 追加: 2θ の補正の係数を 3 つまとめて入れ、そのプロファイル (と、背景として参照しているもの) を変換し直す</summary>
    internal void ApplyTwoThetaOffset(DiffractionProfile2 dp, bool does, double c0, double c1, double c2)
    {
        (dp.DoesTwoThetaOffset, dp.TwoThetaOffsetCoeff0, dp.TwoThetaOffsetCoeff1, dp.TwoThetaOffsetCoeff2) = (does, c0, c1, c2);
        //formMain.KeepDegreesFor([dp]); // 261201Cl 追加 // 261202Cl 変更前
        dp.SetConvertedProfile(formMain.HorizontalAxisProperty);
        foreach (var d in LinearProfiles.Dependents(dataSetProfile.DataTableProfile.Items, dp))
            d.SetConvertedProfile(formMain.HorizontalAxisProperty);
        if (ReferenceEquals(formMain.CurrentProfile, dp))
            bindingSource_CurrentChanged(this, EventArgs.Empty); // 欄に出し、当てはめ直す
        formMain.SetDrawRangeLimit();
        formMain.Draw();
    }

    private void buttonChangeSouceXAxis_Click(object sender, EventArgs e)
    {
        if (bindingSourceProfile.Position >= 0)
        {
            DiffractionProfile2 dp = (DiffractionProfile2)((DataRowView)bindingSourceProfile.Current).Row[1];
            //dp.SrcProperty.AxisMode = xAxisUserControl.AxisMode; // 261201Cl 変更前: 線源・線種・単位などの訂正が反映されなかった
            //dp.SrcProperty.EnergyTakeoffAngle = xAxisUserControl.TakeoffAngle;
            //dp.SrcProperty.WaveLength = xAxisUserControl.WaveLength;
            // 261201Cl 変更: 選んだときに画面に出した値から、利用者が変えた項目だけを書き戻す (画面で表せない値や丸めで、触っていない項目が変わらないように)
            var (a, b, p) = (loadedAxis, xAxisUserControl.HorizontalAxisProperty, dp.SrcProperty);
            if (FormMain.IsNeutronEnergy(b))
            {
                formMain.WarnNeutronEnergy();
                return;
            }
            if (a.AxisMode != b.AxisMode) p.AxisMode = b.AxisMode;
            if (a.WaveSource != b.WaveSource) p.WaveSource = b.WaveSource;
            if (a.WaveColor != b.WaveColor) p.WaveColor = b.WaveColor;
            if (a.WaveLength != b.WaveLength) p.WaveLength = b.WaveLength;
            if (a.XrayElementNumber != b.XrayElementNumber) p.XrayElementNumber = b.XrayElementNumber;
            if (a.XrayLine != b.XrayLine) p.XrayLine = b.XrayLine;
            if (a.ElectronAccVolatage != b.ElectronAccVolatage) p.ElectronAccVolatage = b.ElectronAccVolatage;
            if (a.EnergyTakeoffAngle != b.EnergyTakeoffAngle) p.EnergyTakeoffAngle = b.EnergyTakeoffAngle;
            if (a.TofAngle != b.TofAngle) p.TofAngle = b.TofAngle;
            if (a.TofLength != b.TofLength) p.TofLength = b.TofLength;
            if (a.TwoThetaUnit != b.TwoThetaUnit) p.TwoThetaUnit = b.TwoThetaUnit;
            if (a.DspacingUnit != b.DspacingUnit) p.DspacingUnit = b.DspacingUnit;
            if (a.WaveNumberUnit != b.WaveNumberUnit) p.WaveNumberUnit = b.WaveNumberUnit;
            if (a.EnergyUnit != b.EnergyUnit) p.EnergyUnit = b.EnergyUnit;
            if (a.TofTimeUnit != b.TofTimeUnit) p.TofTimeUnit = b.TofTimeUnit;
            (dp.SrcProperty, loadedAxis) = (p, b);
            dp.ExposureTime = numericBoxExposureTime.Value;

            formMain.horizontalAxisUserControl_AxisPropertyChanged();
        }
    }

    private void dataGridViewProfile_CellClick(object sender, DataGridViewCellEventArgs e)
    {
        textBoxComment.Enabled = e.RowIndex >= 0;//コメント欄を有効にするかどうか
        if ((ModifierKeys & (Keys.Control | Keys.Shift)) != 0) // 261201Cl 追加: 複数を選ぶクリックでは、チェックを変えない
        {
            formMain.SelectedProfileIndex = bindingSourceProfile.Position;
            return;
        }
        formMain.dataGridViewProfiles_CellClick(sender, e);
    }

    bool skipEvent = false;
    public void bindingSource_CurrentChanged(object sender, EventArgs e)
    {
        if (skipEvent) return;
        if (bindingSourceProfile.Position >= 0)
        {
            skipEvent = true;
            DiffractionProfile2 dp = (DiffractionProfile2)((DataRowView)bindingSourceProfile.Current).Row[1];
            colorControlLineColor.Color = Color.FromArgb(dp.ColorARGB.Value);

            //TwoThetaOffset関連
            checkBoxTwoThetaOffset.Checked = flowLayoutPanelTwoThetaOffset.Visible = dp.DoesTwoThetaOffset;
            numericBoxTwhoThetaOffsetCoeff0.Value = dp.TwoThetaOffsetCoeff0;
            numericBoxTwhoThetaOffsetCoeff1.Value = dp.TwoThetaOffsetCoeff1;
            numericBoxTwhoThetaOffsetCoeff2.Value = dp.TwoThetaOffsetCoeff2;

            //MaskingRange関連
            checkBoxMaskingMode.Checked = flowLayoutPanelMaskingMode.Visible = dp.DoesMaskAndInterpolate;
            listBoxMaskRanges.Items.Clear();
            listBoxMaskRanges.Items.AddRange(dp.maskingRanges.ToArray());
            numericBoxInterpolationOrder.Value = dp.InterpolationOrder;
            numericBoxInterpolationPoints.Value = dp.InterpolationPoints;

            //Smoothing関連
            checkBoxSmoothing.Checked = flowLayoutPanelSmoothing.Visible = dp.DoesSmoothing;
            numericBoxSmoothingSavitzkyAndGolayM.Value = dp.SazitkyGorayM;
            numericBoxSmoothingSavitzkyAndGolayN.Value = dp.SazitkyGorayN;
            //260712Cl 重複行削除: 上の checkBoxSmoothing.Checked = flowLayoutPanelSmoothing.Visible = dp.DoesSmoothing; と同一文の重複だった

            checkBoxRemoveKalpha2.Checked = dp.DoesRemoveKalpha2;

            //ShiftX関連
            checkBoxShiftHorizontalAxis.Checked = numericBoxShiftHorizontalAxis.Enabled = dp.IsShiftX;
            numericBoxShiftHorizontalAxis.Value = dp.ShiftX;

            //Background関連
            checkBoxBackgroundSubtraction.Checked = flowLayoutPanelBackgroundSubtraction.Visible = dp.SubtractBackground;
            radioButtonBagkgroundBSpline.Checked = flowLayoutPanelBackgroundBSpline.Enabled = dp.BgMode == BackgroundMode.BSplineCurve;
            radioButtonBackgroundReferrence.Checked = flowLayoutPanelBackgroundReferrence.Enabled = dp.BgMode == BackgroundMode.ReferrenceProfile;
            // 261201Cl 追加: 参照先と倍率も、選んだプロファイルのものを画面に出す (一覧に無い参照 (pdi2 に保存されたもの) のときは、空欄にする)
            if (dp.BackgroundReferrenceProfile != null)
                comboBoxBackgroundReferrence.SelectedIndex = -1;
            if (dp.BackgroundReferrenceProfile != null)
                for (int i = 0; i < dataSetProfile.DataTableProfile.Rows.Count && i < comboBoxBackgroundReferrence.Items.Count; i++)
                    if (ReferenceEquals(((DiffractionProfile2)dataSetProfile.DataTableProfile.Rows[i][1]).Profile, dp.BackgroundReferrenceProfile))
                        comboBoxBackgroundReferrence.SelectedIndex = i;
            numericBoxBackgroundReferrenceScale.Value = dp.BackgroundReferrenceScale;

            //FFT関連
            checkBoxBandPassFilter.Checked = flowLayoutPanelBandPassFilter.Visible = dp.DoesBandpassFilter;
            checkBoxHighPassFilter.Checked = dp.DoesHighPath;
            checkBoxLowPassFilter.Checked = dp.DoesLowPath;
            if (dp.Profile.Pt.Count > 2)
            {
                double max = 1 / (dp.Profile.Pt[1].X - dp.Profile.Pt[0].X);
                double min = 1 / (dp.Profile.Pt[^1].X - dp.Profile.Pt[0].X);
                int decimalPlaces = min > 1 ? 0 : -(int)Math.Log10(min) + 1;

                if (!double.IsInfinity(max) && !double.IsInfinity(min))
                {
                    numericBoxHighPass.Maximum = !double.IsInfinity(max) ? max : numericBoxHighPass.Maximum;
                    numericBoxHighPass.Minimum = !double.IsInfinity(min) ? min : numericBoxHighPass.Minimum;
                    numericBoxHighPass.DecimalPlaces = decimalPlaces;
                    numericBoxHighPass.UpDown_Increment = !double.IsInfinity(min) ? min : numericBoxHighPass.UpDown_Increment;
                    if (double.IsNaN(dp.HighPathLimit) || dp.HighPathLimit > max || dp.HighPathLimit < min)
                        dp.HighPathLimit = min;
                    numericBoxHighPass.Value = dp.HighPathLimit;

                    numericBoxLowPass.Maximum = !double.IsInfinity(max) ? max : numericBoxHighPass.Maximum;
                    numericBoxLowPass.Minimum = min;
                    numericBoxLowPass.DecimalPlaces = decimalPlaces;
                    numericBoxLowPass.UpDown_Increment = !double.IsInfinity(max) ? (max / 100) : (numericBoxHighPass.Maximum / 100);
                    if (double.IsNaN(dp.LowPathLimit) || dp.LowPathLimit > max || dp.LowPathLimit < min)
                        dp.LowPathLimit = max;
                    numericBoxLowPass.Value = dp.LowPathLimit;
                }
            }
            //FFT関連ここまで

            //Normarize関連
            checkBoxNormarizeIntensity.Checked = flowLayoutPanelNormarizeIntensity.Visible = dp.DoesNormarizeIntensity;
            radioButtonNormarizeAverage.Checked = dp.NormarizeAsAverage;
            radioButtonNormarizeMaximum.Checked = !dp.NormarizeAsAverage;
            numericBoxNormarizeIntensity.Value = Math.Max(Math.Min(numericBoxNormarizeIntensity.Maximum, dp.NormarizeIntensity), numericBoxNormarizeIntensity.Minimum);
            numericBoxNormarizeRangeHigh.Value = dp.NormarizeRangeEnd;
            numericBoxNormarizeRangeLow.Value = dp.NormarizeRangeStart;

            //露出時間
            numericBoxExposureTime.Value = dp.ExposureTime;

            //横軸関連
            //xAxisUserControl.AxisMode = dp.SrcProperty.AxisMode;
            //xAxisUserControl.WaveSource = dp.SrcProperty.WaveSource;
            //xAxisUserControl.WaveColor = dp.SrcProperty.WaveColor;
            //xAxisUserControl.XrayNumber = dp.SrcProperty.XrayElementNumber;
            //xAxisUserControl.XrayLine = dp.SrcProperty.XrayLine;
            //if (dp.SrcProperty.XrayElementNumber == 0)
            //    xAxisUserControl.WaveLength = dp.SrcProperty.WaveLength;
            //xAxisUserControl.TakeoffAngle = dp.SrcProperty.EnergyTakeoffAngle; // 261201Cl 変更前 (ここまで): 単位・TOF の角度と距離などが、前に選んだ測定のまま残った
            xAxisUserControl.HorizontalAxisProperty = dp.SrcProperty; // 261201Cl 変更
            loadedAxis = xAxisUserControl.HorizontalAxisProperty;

            //   if(xAxisUserControl.WaveSource== WaveSource.Xray && xAxisUserControl.XrayWaveSourceElementNumber!=0 && xAxisUserControl.XrayWaveSourceLine == XrayLine.Ka)
            //       numericBoxKalpha1.Value = 

            textBoxProfileName.Text = dp.Name;
            numericBoxLineWidth.Value = dp.LineWidth;
            skipEvent = false;

            formMain.setFrequencyProfile();

            formMain.formFitting.RemovedProfileName = dp.Name + "_new";
            if (formMain.formFitting.Visible)
                formMain.formFitting.Fitting();

            //コメント欄
            textBoxComment.Text = dp.Comment;
        }

        textBoxComment.Enabled = bindingSourceProfile.Position >= 0;
        formMain.checkBoxAll.Enabled = bindingSourceProfile.Position >= 0;
        //formMain.Draw();

    }

    private void colorControlLineColor_ColorChanged(object sender, EventArgs e)
    {
        if (skipEvent) return;

        if (bindingSourceProfile.Position >= 0)
        {
            var dp = (DiffractionProfile2)((DataRowView)bindingSourceProfile.Current).Row[1];
            dp.ColorARGB = colorControlLineColor.Color.ToArgb();

            using var g = Graphics.FromImage((Bitmap)dataSetProfile.DataTableProfile.Rows[bindingSourceProfile.Position][2]); //260712Cl using宣言化 (Graphicsリーク修正)
            g.Clear(colorControlLineColor.Color);
            dataGridViewProfile.Refresh();
            formMain.dataGridViewProfiles.Refresh();
            formMain.Draw();
        }
    }
    private void textBoxProfileName_TextChanged(object sender, EventArgs e)
    {
        if (skipEvent) return;
        bindingSource_ListChanged(new object(), new ListChangedEventArgs(ListChangedType.ItemChanged, 0));
        if (bindingSourceProfile.Position >= 0)
        {
            var dp = (DiffractionProfile2)((DataRowView)bindingSourceProfile.Current).Row[1];
            dp.Name = textBoxProfileName.Text;
            dataGridViewProfile.Refresh();
            formMain.dataGridViewProfiles.Refresh();
        }
    }

    private void numericUpDownLineWidth_ValueChanged(object sender, EventArgs e)
    {
        if (skipEvent) return;
        if (bindingSourceProfile.Position >= 0)
        {
            var dp = (DiffractionProfile2)((DataRowView)bindingSourceProfile.Current).Row[1];
            dp.LineWidth = (float)numericBoxLineWidth.Value;
        }
        formMain.Draw();
    }



    private void radioButtonAverage_CheckedChanged(object sender, EventArgs e)
    {
        if (radioButtonAverage.Checked)
        {
            listBoxTwoProfiles2.Visible = false;
            flowLayoutPanelFourCalculator.Visible = false;
            listBoxTwoProfiles1.SelectionMode = SelectionMode.MultiExtended;
        }
        else if (radioButtonProfileAndValue.Checked)
        {
            listBoxTwoProfiles2.Visible = false;
            radioButtonDivision.Visible = false;
            radioButtonSubtraction.Visible = false;
            flowLayoutPanelFourCalculator.Visible = true;
            numericalTextBoxTargetValue.Visible = true;
            listBoxTwoProfiles1.SelectionMode = SelectionMode.One;

        }
        else if (radioButtonTwoProfiles.Checked)
        {
            listBoxTwoProfiles2.Visible = true;
            radioButtonDivision.Visible = true;
            radioButtonSubtraction.Visible = true;
            flowLayoutPanelFourCalculator.Visible = true;
            numericalTextBoxTargetValue.Visible = false;
            listBoxTwoProfiles1.SelectionMode = SelectionMode.One;
        }
    }


    public void bindingSource_ListChanged(object sender, ListChangedEventArgs e)
    {
        listBoxTwoProfiles1.Items.Clear();
        listBoxTwoProfiles2.Items.Clear();
        try
        {
            for (int i = 0; i < dataSetProfile.DataTableProfile.Rows.Count; i++)
            {
                var str = ((DiffractionProfile2)dataSetProfile.DataTableProfile.Rows[i][1]).Name;
                listBoxTwoProfiles1.Items.Add(str);
                listBoxTwoProfiles2.Items.Add(str);
            }
        }
        catch { }
    }

    public void buttonCalculate_Click(object sender, EventArgs e)
    {
        //260712Cl 未使用のGDIオブジェクト生成(bmp/g)を削除: 以降未参照かつ未Disposeでリークしていた (行アイコンはFormMain.AddProfileToCheckedListBoxが別途生成)
        var c = formMain.generateRandomColor();

        var p = new Profile();

        // 261201Cl 変更: 演算は、リニアの強度に変換した複製で行う (結果は追加のときに画面の設定で変換される。以前は対数表示のとき、対数の値どうしを演算していた)。
        //   背景に他のプロファイルを参照しているものは参照先から順に変換し、参照が循環しているときは演算しない
        var selected = listBoxTwoProfiles1.SelectedIndices.Cast<int>().Concat(radioButtonTwoProfiles.Checked ? listBoxTwoProfiles2.SelectedIndices.Cast<int>() : [])
            .Distinct().Select(i => (DiffractionProfile2)dataSetProfile.DataTableProfile.Rows[i][1]).ToArray();
        if (!LinearProfiles.TryCreate(dataSetProfile.DataTableProfile.Items, selected, formMain.HorizontalAxisProperty, out var linear, out var reason))
        {
            MessageBox.Show(this, reason, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (selected.Select(d => d.Mode).Distinct().Count() > 1) // 261202Cl 追加: 方位角 χ (Radial) と同心円積分の X を混ぜて演算しない
        {
            MessageBox.Show(this, PdiText.RadialMixed, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (!calculateProfiles(p, linear)) return;

        var output = new DiffractionProfile2
        {
            SourceProfile = p,
            Name = textBoxOutputFilename.Text,
            ColorARGB = c.ToArgb(),

        };

        //output.SrcProperty.WaveSource = formMain.WaveSource;
        //output.SrcProperty.WaveColor = formMain.WaveColor;
        //output.SrcProperty.AxisMode = formMain.AxisMode;
        //output.SrcProperty.XrayElementNumber = formMain.XraySourceElementNumber;
        //output.SrcProperty.XrayLine = formMain.XraySourceLine;
        //output.SrcProperty.WaveLength = formMain.WaveLength;
        //output.SrcProperty.EnergyTakeoffAngle = formMain.TakeoffAngle;
        //output.SrcProperty.TofAngle = formMain.TakeoffAngle;
        //output.SrcProperty.TofLength = formMain.TofLength;
        //output.SrcProperty = formMain.HorizontalAxisProperty; // 261202Cl 変更前: Radial どうしの結果も同心円積分 (表示の横軸) とされ、横軸を替えると χ が 2θ として換算された
        // 261202Cl 変更: 結果は入力の種類を引き継ぐ。Radial (X は方位角 χ、換算されない) なら、元の Src (積分半径の種類と波長) も入力から写す
        output.Mode = selected[0].Mode;
        output.SrcProperty = output.Mode == DiffractionProfileMode.Radial ? selected[0].SrcProperty : formMain.HorizontalAxisProperty;

        formMain.AddProfileToCheckedListBox(output, true, true);

        // 260712Cl 記法近代化: try/catch+Convert.ToInt32 → int.TryParse (例外を制御フローに使わない)
        if (textBoxOutputFilename.Text.Length >= 2 && int.TryParse(textBoxOutputFilename.Text[^2..], out var seqNo)) //260712Cl 旧: out var n (同メソッド内の誤差計算ループの n と衝突するため改名)
            textBoxOutputFilename.Text = $"{textBoxOutputFilename.Text[..^2]}{seqNo + 1:00}";
    }

    /// <summary>261201Cl 追加: 誤差を使えるか。誤差が強度と対になっていないもの、全部 0 のもの (誤差の無い測定から作られたもの) は、誤差が無いとみなす</summary>
    private static bool HasErrors(Profile p) => p.Err.Count == p.Pt.Count && p.Err.Any(e => e.Y > 0);

    /// <summary>261201Cl 追加: buttonCalculate_Click から分けた演算の本体。演算に使うプロファイルは linear (リニアの強度の複製) から取る。演算できないときは false</summary>
    private bool calculateProfiles(Profile p, Dictionary<DiffractionProfile2, DiffractionProfile2> linear)
    {
        if (radioButtonAverage.Checked && listBoxTwoProfiles1.SelectedIndices.Count >= 1)
        {
            var baseIndex = -1; // 261124Cl 変更: 旧 0 (点の無いプロファイルを基準に選ぶと Pt[^1] で例外)
            var max = double.NegativeInfinity;
            var dp = new DiffractionProfile2[listBoxTwoProfiles1.SelectedIndices.Count];
            for (int i = 0; i < listBoxTwoProfiles1.SelectedIndices.Count; i++)
            {
                dp[i] = linear[(DiffractionProfile2)dataSetProfile.DataTableProfile.Rows[listBoxTwoProfiles1.SelectedIndices[i]][1]];
                if (dp[i].Profile.Pt.Count == 0) continue; // 261124Cl 追加: 点の無いプロファイルは基準にしない
                if (max < dp[i].Profile.Pt[^1].X - dp[i].Profile.Pt[0].X)
                {
                    max = dp[i].Profile.Pt[^1].X - dp[i].Profile.Pt[0].X;
                    baseIndex = i;
                }
            }
            //if (baseIndex < 0) return; // 261201Cl 変更前
            if (baseIndex < 0) return false; // 261201Cl ← 261124Cl 追加: 選んだプロファイルがどれも空
            // 261124Cl 変更前: 各出力点ごとに GetValue と GetErr で入力列を線形探索していた (P 本 × N 点で最悪 O(PN²))。
            //   誤差は err != 0 で数えていたので NaN も足していた
            //p.Pt.Capacity = p.Err.Capacity = dp[baseIndex].Profile.Pt.Count; //260712Cl 初期容量指定 (数万点のList再割当てを抑制)
            //for (int j = 0; j < dp[baseIndex].Profile.Pt.Count; j++)
            //{
            //    p.Pt.Add(new PointD(dp[baseIndex].Profile.Pt[j].X, 0));
            //    p.Err.Add(new PointD(dp[baseIndex].Profile.Pt[j].X, 0));
            //}
            ////強度の積算
            //for (int i = 0; i < dp.Length; i++)
            //    for (int j = 0; j < p.Pt.Count; j++)
            //        p.Pt[j] += new PointD(0, dp[i].Profile.GetValue(p.Pt[j].X, 2, 1) / dp.Length);
            ////誤差の計算
            //for (int j = 0; j < p.Pt.Count; j++)
            //{
            //    int n = 0;
            //    for (int i = 0; i < dp.Length; i++)
            //    {
            //        double err = dp[i].Profile.GetErr(p.Pt[j].X);
            //        if (err != 0)
            //        {
            //            n++;
            //            p.Err[j] += new PointD(0, err * err);
            //        }
            //    }
            //    if (n != 0)
            //        p.Err[j] = new PointD(p.Err[j].X, Math.Sqrt(p.Err[j].Y) / n);
            // 261124Cl 変更: 共有の Profile.GetValuesAndErrors (C-24。昇順なら二分探索) を各プロファイルにつき 1 回呼ぶ。値の規則は GetValue(x, 2, 1)・GetErr(x) と同じ
            var xs = new double[dp[baseIndex].Profile.Pt.Count];
            for (int j = 0; j < xs.Length; j++) xs[j] = dp[baseIndex].Profile.Pt[j].X;
            var sum = new double[xs.Length];
            var errSq = new double[xs.Length];
            var errN = new int[xs.Length];
            static bool inRange(Profile q, double x) => q.Pt.Count > 0 && x >= q.Pt[0].X && x <= q.Pt[^1].X; // 261201Cl 追加: 測った範囲の外では、共有の補間が端の誤差を返す
            for (int i = 0; i < dp.Length; i++)
            {
                var (values, errors) = dp[i].Profile.GetValuesAndErrors(xs);
                var hasErr = HasErrors(dp[i].Profile); // 261201Cl 追加
                for (int j = 0; j < xs.Length; j++)
                {
                    sum[j] += values[j] / dp.Length;
                    //if (double.IsFinite(errors[j]) && errors[j] != 0) // NaN の σ (測っていない点) は数えない // 261201Cl 変更前: 実測の 0 も数えず、欠測が混じると、測ったものだけの誤差になっていた
                    if (hasErr && double.IsFinite(errors[j]) && errors[j] >= 0 && inRange(dp[i].Profile, xs[j])) // 261201Cl 変更
                    {
                        errSq[j] += errors[j] * errors[j];
                        errN[j]++;
                    }
                }
            }
            p.Pt.Capacity = p.Err.Capacity = xs.Length;
            for (int j = 0; j < xs.Length; j++)
            {
                p.Pt.Add(new PointD(xs[j], sum[j]));
                //p.Err.Add(new PointD(xs[j], errN[j] != 0 ? Math.Sqrt(errSq[j]) / errN[j] : 0)); // 261201Cl 変更前: 誤差が無いのに 0 (誤差が無限に小さい) と書いていた
                p.Err.Add(new PointD(xs[j], errN[j] == dp.Length ? Math.Sqrt(errSq[j]) / dp.Length : double.NaN)); // 261201Cl 変更: 全部の測定に誤差がある点だけ (1 本でも欠測なら、平均の誤差も欠測)
            }
        }
        else if (radioButtonTwoProfiles.Checked
            && listBoxTwoProfiles1.SelectedIndex >= 0 && listBoxTwoProfiles2.SelectedIndex >= 0
            && listBoxTwoProfiles1.SelectedIndex != listBoxTwoProfiles2.SelectedIndex)
        {
            // 260712Cl 記法近代化: 配列初期化子 → コレクション式
            DiffractionProfile2[] dp = [
                linear[(DiffractionProfile2)dataSetProfile.DataTableProfile.Rows[listBoxTwoProfiles1.SelectedIndex][1]],
                linear[(DiffractionProfile2)dataSetProfile.DataTableProfile.Rows[listBoxTwoProfiles2.SelectedIndex][1]]];

            bool hasErr0 = HasErrors(dp[0].Profile), hasErr = HasErrors(dp[1].Profile); // 261201Cl 追加
            for (int j = 0; j < dp[0].Profile.Pt.Count; j++)
            {
                p.Pt.Add(new PointD(dp[0].Profile.Pt[j].X, dp[0].Profile.Pt[j].Y));//参照渡しを避けるため
                //p.Err.Add(new PointD(dp[0].Profile.Pt[j].X, j < dp[0].Profile.Err.Count ? dp[0].Profile.Err[j].Y : 0)); // 261201Cl 変更前
                p.Err.Add(new PointD(dp[0].Profile.Pt[j].X, hasErr0 ? dp[0].Profile.Err[j].Y : double.NaN)); // 261201Cl 変更: 誤差が無いときは欠測 (GSAS などで、誤差 0 の測定値として扱われないように)
            }

            #region 261111Cl 変更前
            //for (int j = 0; j < p.Pt.Count; j++)
            //    if (radioButtonAddition.Checked)//足し算
            //    {
            //        //p.Pt[j].Y = p.Pt[j].Y + dp[1].Profile.GetValue(p.Pt[j].X, 1, 0);
            //        p.Pt[j] = new PointD(p.Pt[j].X, p.Pt[j].Y + dp[1].Profile.GetValue(p.Pt[j].X, 1, 0));
            //
            //        double err1 = p.Err[j].Y, err2 = dp[1].Profile.GetErr(p.Pt[j].X);
            //        //p.Err[j].Y = Math.Sqrt(err1 * err1 + err2 * err2);
            //        p.Err[j] = new PointD(p.Err[j].X, Math.Sqrt(err1 * err1 + err2 * err2));
            //    }
            //    else if (radioButtonSubtraction.Checked)//引き算
            //    {
            //        //p.Pt[j].Y = p.Pt[j].Y - dp[1].Profile.GetValue(p.Pt[j].X, 1, 0);
            //        p.Pt[j] = new PointD(p.Pt[j].X, p.Pt[j].Y - dp[1].Profile.GetValue(p.Pt[j].X, 1, 0));
            //        double err1 = p.Err[j].Y, err2 = dp[1].Profile.GetErr(p.Pt[j].X);
            //        //p.Err[j].Y = Math.Sqrt(err1 * err1 + err2 * err2);
            //        p.Err[j] = new PointD(p.Err[j].X, Math.Sqrt(err1 * err1 + err2 * err2));
            //    }
            //    else if (radioButtonMutiplication.Checked)//掛け算
            //    {
            //        //p.Pt[j].Y = p.Pt[j].Y * dp[1].Profile.GetValue(p.Pt[j].X, 1, 0);
            //        p.Pt[j] = new PointD(p.Pt[j].X, p.Pt[j].Y * dp[1].Profile.GetValue(p.Pt[j].X, 1, 0));
            //        double err1 = p.Err[j].Y / p.Err[j].Y, err2 = dp[1].Profile.GetErr(p.Pt[j].X) / dp[1].Profile.GetValue(p.Pt[j].X, 1, 0);
            //        if (Math.Abs(err1) > 10E-10 && Math.Abs(err2) > 10E-10)
            //            //p.Err[j].Y = p.Pt[j].Y * Math.Sqrt(err1 * err1 + err2 * err2);
            //            p.Err[j] = new PointD(p.Err[j].X, p.Pt[j].Y * Math.Sqrt(err1 * err1 + err2 * err2));
            //    }
            //    else if (radioButtonDivision.Checked)
            //    {
            //        if (Math.Abs(dp[1].Profile.GetValue(p.Pt[j].X, 1, 0)) < 10E-10)
            //        {
            //            p.Pt.RemoveAt(j);
            //            p.Err.RemoveAt(j);
            //        }
            //        else
            //        {
            //            //p.Pt[j].Y = p.Pt[j].Y / dp[1].Profile.GetValue(p.Pt[j].X, 1, 0);
            //            p.Pt[j] = new PointD(p.Pt[j].X, p.Pt[j].Y / dp[1].Profile.GetValue(p.Pt[j].X, 1, 0));
            //            double err1 = p.Err[j].Y / p.Err[j].Y, err2 = dp[1].Profile.GetErr(p.Pt[j].X) / dp[1].Profile.GetValue(p.Pt[j].X, 1, 0);
            //            if (Math.Abs(err1) > 10E-10 && Math.Abs(err2) > 10E-10)
            //                //p.Err[j].Y = p.Pt[j].Y * Math.Sqrt(err1 * err1 + err2 * err2);
            //                p.Err[j] = new PointD(p.Err[j].X, p.Pt[j].Y * Math.Sqrt(err1 * err1 + err2 * err2));
            //        }
            //    }
            #endregion
            // 261111Cl 変更: (1) 掛け算・割り算の誤差が Err/Err (常に 1) を相対誤差に使っていた → 誤差伝播の式 (掛け算 σz² = (y·σx)² + (x·σy)²、割り算 σz² = (σx² + (z·σy)²) / y²) に。
            //   x の値は書き換え前に取る。σx か σy の一方が 0 でも正しく伝播する (旧: 一方が ~0 だと σx のまま残していた)。誤差は非負
            // (2) 割り算で RemoveAt した後に j-- が無く、次の点を飛ばしていた (3) ラジオボタンの状態をループの外で読む
            bool isAddition = radioButtonAddition.Checked, isSubtraction = radioButtonSubtraction.Checked,
                isMultiplication = radioButtonMutiplication.Checked, isDivision = radioButtonDivision.Checked;
            double getErr(double x) => hasErr && x >= dp[1].Profile.Pt[0].X && x <= dp[1].Profile.Pt[^1].X ? dp[1].Profile.GetErr(x) : double.NaN; // 261201Cl 追加 (測った範囲の外も、誤差なしとする)
            for (int j = 0; j < p.Pt.Count; j++)
                if (isAddition)//足し算
                {
                    p.Pt[j] = new PointD(p.Pt[j].X, p.Pt[j].Y + dp[1].Profile.GetValue(p.Pt[j].X, 1, 0));
                    double err1 = p.Err[j].Y, err2 = getErr(p.Pt[j].X); // 261201Cl ← dp[1].Profile.GetErr
                    p.Err[j] = new PointD(p.Err[j].X, Math.Sqrt(err1 * err1 + err2 * err2));
                }
                else if (isSubtraction)//引き算
                {
                    p.Pt[j] = new PointD(p.Pt[j].X, p.Pt[j].Y - dp[1].Profile.GetValue(p.Pt[j].X, 1, 0));
                    double err1 = p.Err[j].Y, err2 = getErr(p.Pt[j].X); // 261201Cl ← dp[1].Profile.GetErr
                    p.Err[j] = new PointD(p.Err[j].X, Math.Sqrt(err1 * err1 + err2 * err2));
                }
                else if (isMultiplication)//掛け算
                {
                    double x = p.Pt[j].Y, y = dp[1].Profile.GetValue(p.Pt[j].X, 1, 0);
                    double sx = p.Err[j].Y, sy = getErr(p.Pt[j].X); // 261201Cl ← dp[1].Profile.GetErr
                    p.Pt[j] = new PointD(p.Pt[j].X, x * y);
                    p.Err[j] = new PointD(p.Err[j].X, Math.Sqrt(y * sx * (y * sx) + x * sy * (x * sy)));
                }
                else if (isDivision)//割り算
                {
                    double y = dp[1].Profile.GetValue(p.Pt[j].X, 1, 0);
                    if (Math.Abs(y) < 10E-10)
                    {
                        p.Pt.RemoveAt(j);
                        p.Err.RemoveAt(j);
                        j--;
                    }
                    else
                    {
                        double z = p.Pt[j].Y / y;
                        double sx = p.Err[j].Y, sy = getErr(p.Pt[j].X); // 261201Cl ← dp[1].Profile.GetErr
                        p.Pt[j] = new PointD(p.Pt[j].X, z);
                        p.Err[j] = new PointD(p.Err[j].X, Math.Sqrt(sx * sx + z * sy * (z * sy)) / Math.Abs(y));
                    }
                }
        }
        else if (radioButtonProfileAndValue.Checked && listBoxTwoProfiles1.SelectedIndex >= 0)
        {
            var dp = linear[(DiffractionProfile2)dataSetProfile.DataTableProfile.Rows[listBoxTwoProfiles1.SelectedIndex][1]];
            var hasErr = HasErrors(dp.Profile); // 261201Cl 追加
            for (int j = 0; j < dp.Profile.Pt.Count; j++)
            {
                p.Pt.Add(new PointD(dp.Profile.Pt[j].X, dp.Profile.Pt[j].Y));//参照渡しを避けるため
                //p.Err.Add(new PointD(dp.Profile.Pt[j].X, j < dp.Profile.Err.Count ? dp.Profile.Err[j].Y : 0)); // 261201Cl 変更前
                p.Err.Add(new PointD(dp.Profile.Pt[j].X, hasErr ? dp.Profile.Err[j].Y : double.NaN)); // 261201Cl 変更
            }

            //for (int j = 0; j < p.Pt.Count; j++)
            //    if (radioButtonAddition.Checked)
            //        //p.Pt[j].Y = p.Pt[j].Y + numericalTextBoxTargetValue.Value;
            //        p.Pt[j] = new PointD(p.Pt[j].X, p.Pt[j].Y + numericalTextBoxTargetValue.Value);
            //    else if (radioButtonMutiplication.Checked)
            //    {
            //        //p.Pt[j].Y = p.Pt[j].Y * numericalTextBoxTargetValue.Value;
            //        p.Pt[j] = new PointD(p.Pt[j].X, p.Pt[j].Y * numericalTextBoxTargetValue.Value);
            //        // p.Err[j].Y = p.Err[j].Y * numericalTextBoxTargetValue.Value;
            //        p.Err[j] = new PointD(p.Err[j].X, p.Err[j].Y * numericalTextBoxTargetValue.Value);
            //    }
            // 261111Cl 変更: UI の値 (ラジオボタン・数値欄) をループの外で 1 回だけ読む。計算は同じ
            bool isAddition = radioButtonAddition.Checked, isMultiplication = radioButtonMutiplication.Checked;
            double targetValue = numericalTextBoxTargetValue.Value;
            for (int j = 0; j < p.Pt.Count; j++)
                if (isAddition)
                    p.Pt[j] = new PointD(p.Pt[j].X, p.Pt[j].Y + targetValue);
                else if (isMultiplication)
                {
                    p.Pt[j] = new PointD(p.Pt[j].X, p.Pt[j].Y * targetValue);
                    p.Err[j] = new PointD(p.Err[j].X, p.Err[j].Y * Math.Abs(targetValue)); // 261201Cl 絶対値に変更: 負の数を掛けると誤差が負になった
                }
        }
        else
            return false;

        return true;
    }

    #region マスク関連

    public void AddMaskRange(DiffractionProfile2.MaskingRange range)
    {
        if (bindingSourceProfile.Position < 0) return;
        DiffractionProfile2 dp = (DiffractionProfile2)((DataRowView)bindingSourceProfile.Current).Row[1];
        dp.maskingRanges.Add(range);
        listBoxMaskRanges.Items.Add(range);
    }
    public DiffractionProfile2.MaskingRange[] GetMaskRanges()
    {
        if (bindingSourceProfile.Position < 0) return null;
        DiffractionProfile2 dp = (DiffractionProfile2)((DataRowView)bindingSourceProfile.Current).Row[1];
        return dp.maskingRanges.ToArray();
    }
    public bool SortMaskRanges()
    {
        if (bindingSourceProfile.Position < 0) return false;
        DiffractionProfile2 dp = (DiffractionProfile2)((DataRowView)bindingSourceProfile.Current).Row[1];
        bool flag = dp.SortMaskRanges();
        skipEvent = true;
        for (int i = 0; i < dp.maskingRanges.Count; i++)
            listBoxMaskRanges.Items[i] = dp.maskingRanges[i];
        skipEvent = false;
        return flag;
    }
    public void SetMaskRange(int[] index, double x)
    {
        //260712Cl バグ修正: 旧は先頭で skipEvent=true にしていたため、下の2ガードで早期returnすると skipEvent=true のまま残り、以後すべてのプロファイル更新イベントが恒久無効化されていた。ガードの後で立てる。
        if (index == null || index.Length != 2) return;
        if (bindingSourceProfile.Position < 0) return;
        skipEvent = true;
        DiffractionProfile2 dp = (DiffractionProfile2)((DataRowView)bindingSourceProfile.Current).Row[1];
        if (index[0] >= 0 && index[0] < dp.maskingRanges.Count && index[1] >= 0 && index[1] < 2)
        {
            dp.maskingRanges[index[0]].X[index[1]] = x;
            listBoxMaskRanges.Items[index[0]] = dp.maskingRanges[index[0]];
        }
        skipEvent = false;
    }
    public void DeleteMaskRange(int index)
    {
        if (bindingSourceProfile.Position < 0) return;
        DiffractionProfile2 dp = (DiffractionProfile2)((DataRowView)bindingSourceProfile.Current).Row[1];
        if (listBoxMaskRanges.Items.Count > index && dp.maskingRanges.Count > index)
        {
            dp.maskingRanges.RemoveAt(index);
            listBoxMaskRanges.Items.RemoveAt(index);
        }
    }
    private void buttonDeleteMask_Click(object sender, EventArgs e)
    {
        if (bindingSourceProfile.Position < 0 || listBoxMaskRanges.SelectedIndex < 0) return;
        var dp = (DiffractionProfile2)((DataRowView)bindingSourceProfile.Current).Row[1];
        int n = listBoxMaskRanges.SelectedIndex;
        if (n >= 0)
        {
            listBoxMaskRanges.Items.RemoveAt(n);
            dp.maskingRanges.RemoveAt(n);
        }

        if (n < listBoxMaskRanges.Items.Count)
            listBoxMaskRanges.SelectedIndex = n;
        else
            listBoxMaskRanges.SelectedIndex = n - 1;
        SetCurrentProfile();
    }

    private void buttonDeleteAllMask_Click(object sender, EventArgs e)
    {
        if (bindingSourceProfile.Position < 0) return;
        var dp = (DiffractionProfile2)((DataRowView)bindingSourceProfile.Current).Row[1];
        listBoxMaskRanges.Items.Clear();
        dp.maskingRanges.Clear();
        SetCurrentProfile();
    }

    private void listBoxMaskRanges_SelectedIndexChanged(object sender, EventArgs e)
    {
        if (skipEvent) return;
        formMain.Draw();
    }


    private void toolStripMenuItemSaveMaskingRange_Click(object sender, EventArgs e)
    {
        //if(bindingSourceProfile.Position<0)return;
        //DiffractionProfile dp = (DiffractionProfile)((DataRowView)bindingSourceProfile.Current).Row[1];
        //if(dp.maskingRanges.Count<1)return;

        //var dlg = new SaveFileDialog();
        //dlg.Filter = "*.mas|*.mas";
        //if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
        //{

        //    try
        //    {
        //        using (Stream stream = new FileStream(dlg.FileName, FileMode.Create, FileAccess.Write))
        //        {
        //            var serializer = new XmlSerializer(typeof());
        //            serializer.Serialize(stream, dp.InterpolationOrder);
        //            serializer.Serialize(stream, dp.InterpolationPoints);
        //            serializer.Serialize(stream, dp.maskingRanges.Count);
        //            for (int i = 0; i < dp.maskingRanges.Count; i++)
        //                serializer.Serialize(stream, dp.maskingRanges[i]);
        //        }

        //    }
        //    catch {  }
        //}
    }

    private void toolStripMenuItemReadMaskingRange_Click(object sender, EventArgs e)
    {
        using var dlg = new OpenFileDialog { Filter = "*.mas|*.mas" }; //260712Cl using宣言化 (OpenFileDialog解放)
        if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            readMaskingRanges(dlg.FileName);
    }
    private void readMaskingRanges(string filename)
    {
        //if (bindingSourceProfile.Position < 0) return;
        //DiffractionProfile dp = (DiffractionProfile)((DataRowView)bindingSourceProfile.Current).Row[1];
        //try
        //{
        //    buttonDeleteAllMask_Click(new object(), new EventArgs());
        //    using (Stream stream = new FileStream(filename, FileMode.Open, FileAccess.Read))
        //    {
        //        var serializer = new XmlSerializer();
        //        {
        //            numericUpDownInterpolationOrder.Value = (int)serializer.Deserialize(stream);
        //            numericUpDownInterpolationPoints.Value = (int)serializer.Deserialize(stream);
        //            int count = (int)serializer.Deserialize(stream);

        //            for (int i = 0; i < count; i++)
        //            {
        //                var range = (DiffractionProfile.MaskingRange)serializer.Deserialize(stream);
        //                AddMaskRange(range);
        //            }
        //        }

        //    }
        //    formMain.Draw();
        //}
        //catch { }
    }

    private void listBoxMaskRanges_DragDrop(object sender, DragEventArgs e)
    {
        //コントロール内にドロップされたとき実行される
        //ドロップされたすべてのファイル名を取得する
        string[] fileName = (string[])e.Data.GetData(DataFormats.FileDrop, false);
        if (fileName.Length == 1)
        {
            if (fileName[0].EndsWith(".mas", StringComparison.OrdinalIgnoreCase)) //260712Cl ToLower().EndsWith → OrdinalIgnoreCase比較
                readMaskingRanges(fileName[0]);
        }
    }

    private void listBoxMaskRanges_DragEnter(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
            e.Effect = DragDropEffects.Copy; //ドラッグされたデータ形式を調べ、ファイルのときはコピーとする
        else
            e.Effect = DragDropEffects.None;//ファイル以外は受け付けない
    }
    #endregion
    private void buttonTwoThetaCalibration_Click(object sender, EventArgs e)
        => formMain.formTwoThetaCalibration.Visible = !formMain.formTwoThetaCalibration.Visible;

    private void buttonTwoThetaOffsetReset_Click(object sender, EventArgs e)
        => TwoThetaOffsetCoeff0 = TwoThetaOffsetCoeff1 = TwoThetaOffsetCoeff2 = 0;

    //private void dataGridViewProfile_KeyDown(object sender, KeyEventArgs e) => formMain.dataGridViewProfiles_KeyDown(sender, e); // 261201Cl 変更前
    private void dataGridViewProfile_KeyDown(object sender, KeyEventArgs e) // 261201Cl 変更: 複数の選択 (Shift+上下、Ctrl+A) は一覧に任せ、Alt+上下で選んだものを動かす
    {
        if (e.Alt && e.KeyCode is Keys.Up or Keys.Down)
        {
            MoveSelectedProfiles(e.KeyCode == Keys.Up ? -1 : 1);
            e.Handled = true;
        }
        else if (!(e.Shift && e.KeyCode is Keys.Up or Keys.Down || e.Control && e.KeyCode == Keys.A))
            formMain.dataGridViewProfiles_KeyDown(sender, e);
    }

}