# 更新履歴

<!-- 261202Cl 新設、同日 ReciPro と同じ形に作り直し: GitHub の Release ページと Version.cs の History には 1 行の要約だけを載せ、各版の詳細はこの頁に書く (作者指示)。
     v.4.459 以降の節は History の 1 行と git の履歴 (本体と共有ライブラリのコミット) から書いた。
     「それ以前の版」は PDIndexer/Version.cs の History から機械で写した (原文のまま)。次の版の日付は、公開のときに入れる。生成: .project-guidance の rn3.py。 -->

PDIndexer の各版で何が変わったかを、このページにまとめます。GitHub の [リリースページ](https://github.com/seto77/PDIndexer/releases) には各版の 1 行の要約とダウンロードのリンクだけを載せ、詳細はここに書きます。v.4.459 以降の版にはそれぞれの節があり、それより前の版は 1 行の要約を並べます。

## v.4.466 (2026-12-XX)

.NET 11 へ移行しました (MSI 版には .NET Desktop Runtime 11.0 が必要です)。プロファイルの結晶相を結晶データベース (新しい形式 cdb4) から探す **結晶相検索** を加えました。計算とファイルの扱いの誤りを多数直したので、変わる値があります。

誤りの多くは 2026 年 11 月のコードとマニュアルの点検で見つかったもので、古くからのものもあります。下の条件で求めた結果は、計算し直してください。PDIndexer・ReciPro・CSManager・IPAnalyzer は同時に新しい版を出します。新旧の版のあいだでは結晶を受け渡せないので、すべて更新してください。

<!-- 公開の前に (共有ライブラリの次の push を取り込んだら、内容を確かめて本文に入れる):
- 負の原子変位パラメータ: 負の B (または U) と、正定値でない異方性テンソルの負の方向を 0 とみなす (CSManager の頁の文に合わせる)。
- IPAnalyzer の Radial のプロファイル: 方位角 χ を回折角として換算しない (便り r6 の ①)。
-->

- **動作環境**: .NET 11 で動きます。MSI 版には .NET Desktop Runtime 11.0 が必要です (.NET Runtime だけでは動きません)。ポータブル ZIP はランタイムを同梱しています。
- **結晶相検索 (新機能)**: `Ctrl+Shift+K` か、ツールバーの `結晶相検索 (K)` で開きます。プロファイルのピーク (自動で検出、または手で選ぶ) を説明できる結晶相を、AMCSD (設定により COD も) から探して見込みの高い順に並べ、選んだ候補の回折線をプロファイルに重ねます。単色の X 線で 2θ で測ったプロファイルでは、回折線の強度も照合します。含める元素と除く元素を選べ、格子の伸縮 (最大 ±10 %) で、高圧・高温で格子が縮んだ (伸びた) 試料にも合わせられます。結晶リストでチェックした結晶のピークを除いて、次の相を探すこともできます。[結晶相検索](9-phase-finder.md) を参照してください。
- **結晶データベース (cdb4)**: 結晶ごとに、粉末回折線 (位置と X 線の強度) を収めました。同梱の AMCSD を原本から作り直しました (21,588 件、うち新規 122 件。5,985 件で U13 と U23 が入れ替わっていました)。COD は、手元に無いか最新でないときに、尋ねずにダウンロードします。`.cdb3` のファイルは読めなくなりました。d 値での検索は、Cu Kα での強度が上位の 16 本の回折線を照合するので、見つかる結晶が以前と変わることがあります。格子定数での検索は一度も当たっていませんでしたが (Å・度と nm・ラジアンを比べていました)、使えるようになりました。重水素を含む結晶は、H を含む結晶として数えます。
- **格子定数の精密化 (修正)**: 格子定数と体積の誤差を、分散共分散行列をすべて使って求めます (体積の誤差は三斜晶以外のどの晶系でも次元が合っておらず、立方晶では 3a²·σa のところ √3·a·σa でした。単斜晶の格子定数の誤差と、三斜晶の角の誤差も誤っていました)。この修正で格子定数そのものは変わりません。反射の重みは、マニュアルのとおり 1/sin²(2θ) です (1/sin²θ では高角の反射を軽く扱い、2θ ≈ 150° までの反射を使ったモンテカルロ法の試験で、誤差が 6〜15 % 大きく出ていました。約 105° より下の反射だけなら、差は 3 % 以下です)。センチ度とミリラジアンの横軸でも、結果が単位によらなくなりました (以前は最大 163 % 変わりました)。菱面体軸の三方晶は、a と α で精密化します (以前は、たとえばコランダムが a = 7.66 Å・γ = 120° になりました)。
- **ピークフィッティング (修正)**: `X Err` は、当てはめたピーク位置の標準誤差です (以前の値はノイズによらず、強度に反比例していたので、実際の誤差との決まった関係がありませんでした。合成データの試験では 160〜330 倍でした)。以前は、左右の指数が違うと Split Pearson VII の積分がずれ (試験で約 5 %)、A = −1 で発散していました。Pseudo Voigt の当てはめでは、π 倍大きい微分を使っていました。R の列に、別の試行の残差が出ることがありました。範囲を変えて結晶の反射が増減すると (先頭の反射が外れたときなど)、反射ごとの設定 (探索範囲・半値幅・関数・チェック) と当てはめた値が、隣の反射に移っていました。`Simple` は `Search Range` の全体を探し (度の横軸・Cu Kα では 1/4 の幅でした)、最大の位置だけを測ります。`パターン分解` の `個々の結晶に対して` は、結晶ごとにピークをまとめます (以前は、`すべての結晶に対して` と同じく全部の結晶をまとめていました)。探索範囲が重なるピークは、必ず一緒に解きます。
- **2θ オフセットと Kα2**: `1. 2θ オフセット` の補正は、測定した 2θ に対して、横軸の換算と `横軸シフト` の前に行うので、どの横軸でも正しく効きます (以前は、換算とシフトの後の表示の値に足していました。d・q の横軸では効かず、ラジアン・センチ度・ほかの波長の横軸では、単位や角度を取り違えていました。たとえばラジアンの横軸では a0 = 1 で 1 rad ずれました)。内部標準による較正には、横軸を測定した波長の 2θ (度) にし、標準試料を結晶リストでチェックしてください。横軸のシフトがオンなら、シフトを含めた位置を標準の線に合わせます (以前と同じ)。反射が係数より少ないとき、補正が単調にならないとき、いまの係数の方が良いときは、係数を変えません。`5. Kα2 を除去` は、横軸が測定した波長の 2θ (度) で、縦軸がリニアスケールのときだけ働きます。それ以外のときは、Kα2 を除けなかったプロファイルの名前をステータスバーに示します (以前は、ほかの横軸で誤った位置から引いていました)。
- **結晶と強度の計算 (修正)**: 異方性の U は、直交の格子で非対角の項が効かず (六方晶では U12 が半分)、結晶リストから読んだ結晶ではまったく効いていませんでした。六方晶の設定で、[210]・[120] 方向の 2 回軸、またはそれに垂直な鏡映面から作られる原子は、U の向きをもう一方の軸のものとして扱っていました。Hall 記号の無い CIF は、その空間群の番号の最初の設定で開いていました (530 の設定のうち 299 で起きていました)。Hall 記号は空白を除いて比べていたので、P312 が P3₂、P622 が P6₂ になっていました。原点をずらすと、不確かさ付きの座標が失われていました。三方・六方晶で 1/12 の倍数に近い座標の符号が落ちていました (AMCSD の 36 件)。軸の間の角が 90° から大きく外れた格子では、回折線が抜けることがありました。中性原子の電子線の強度は、Peng の代わりに Kirkland の散乱因子を使います (Peng の近似は s = 2 Å⁻¹ まで 2〜4 % ずれます)。ReciPro・CSManager から受け取った結晶では、不確かさ付きの値が失われていました。該当する結晶は取り込み直してください。
- **d 値の等しいピーク (新しい選択肢)**: `回折線/結晶情報` に `完全に d 値の等しいピークは結合` を加え、既定でオンにしました。結晶学的には非等価でも d 値が完全に等しい反射 (対称心の無い結晶の (hkl) と (−h−k−l)、点群 23 の (120) と (210)、立方晶の (333) と (511) など) を、強度を足した 1 本の線として描き、指数はすべて示します (例: `1 1 1 + 1 1 -1`)。オフにすると、別々の線として描きます。v.4.459〜v.4.465 では、`近接するピークを結合` がオフのとき、対称心の無い結晶の (hkl) と (−h−k−l) が、半分の高さの 2 本の線で描かれていました。
- **状態方程式 (修正)**: MgO (Tange et al. 2009) は低温で圧力が誤っていました (V/V₀ = 1・50 K で −0.67 GPa のところ −2.39 GPa、0 K で NaN)。Pt (Matsui et al. 2009) は、T₀ が 300 K でなくても基準状態で 0 GPa になります。K₀・V₀ が温度に依る 3 次の Vinet の式は、常に 0 GPa を返していました。q = 0 の Mie–Grüneisen の式では、熱圧力が抜けていました。Shim et al. (2002) の金のスケールが「Sim (02)」になっていました。結晶の状態方程式のタブでは、別の結晶を選んでも Vinet の係数 (η・β・ψ) が切り替わっていませんでした。
- **nxs とエネルギー分散のファイル**: nxs の較正の係数 a0・a1・a2 と低エネルギーの下限は、表示の単位によらず eV 基準です。keV 相当の係数を入れていた場合は、3 つとも 1000 倍してください (例: 0, 0.0666, 0 → 0, 66.6, 0)。フレームの和は桁あふれしなくなり、検出器は `ch00`・`ch01` の名前になり (以前は両方とも「… - System.Int32[,]」で、CSV が上書きし合っていました)、係数を較正履歴のファイルから選べます。XBM・RPT・NPD の取り出し角の既定値は 5° です (0° でした)。RPT・NPD のファイルに書かれた取り出し角は、小数点がカンマの地域設定でも正しく読みます (4.95 を 495 と読んでいました)。
- **pdi2・結晶リスト・書き出し**: `.pdi2` を開くと、両端の強度 0 の点・誤差・1 nm より長い波長・背景の設定を、保存したまま読みます (参照プロファイルの背景だけは、オフで始まります)。`.pdi`・`.pdi2`・結晶リストは、開いただけで書き換わることがなくなりました (以前は、プロファイルのファイルの「pt」がすべて「Pt」に変わっていました)。これらの保存は一時ファイルを経由します。CSV・TSV は小数点に「.」を使います。縦軸が対数のときは、保存のダイアログで log10 のファイルの種類を選ばないかぎり、線形の強度を書きます (以前は、知らせずに log10 の値を書いていました)。GSAS 形式は、2θ を表示の単位からセンチ度に換算し (単位によらず 100 倍していました)、測定の誤差を保ち、無い誤差だけを √I (CPS では √(I/T)) で埋めます。版の番号が無い・読めないときに、設定 (マクロや装置の係数も) をすべて消すことはなくなりました。4.440 より前の版の設定は、`PDIndexer_backup` に写してから消します。読めない結晶リスト (`default.xml`) やマクロは、写しを残してから続けます。
- **連続分析とプロファイル**: 連続分析は、表示の横軸から d を求め、2θ を度で書きます (d・ラジアン・センチ度の横軸では、両方とも誤っていました)。求められなかった値は NaN です (以前は、前のプロファイルの値が残ることがありました)。対数・CPS は、新しいプロファイルにもすぐに効きます。縦軸が対数のときも、プロファイルの演算・当てはめたピークの除去・GSAS の書き出しは、線形の強度 (対数にする前の強度。CPS はそのまま) で行います (以前は log10 の値を使っていました)。エラーバーは、換算した誤差で描きます (CPS・露出 10 秒では 10 倍の長さでした)。プロファイルの積と商でも、誤差を伝播させます (以前は、相対誤差を常に 1 としていました)。
- **ほかの変更**: `プロファイル情報` の一覧で、複数のプロファイルをまとめて上下に動かせます。中性子のエネルギー軸は、換算を直すまで使えません (TOF か d を使ってください)。ns で読んだ TOF を 1000 で 2 回割らなくなりました。波長の欄で X 線・電子線・中性子を切り替えると、それぞれ最後のエネルギーに戻ります (Cu Kα が約 0.063 keV の電子線になっていました)。`ファイルを監視` は、IPAnalyzer が書いた `.pdi2` も検出します。Cell Finder は 1 回の試行が 1.3〜6 倍速くなり、`Send d-values` は観測した d を送ります。共有のウィンドウと欄の誤りも直しました (`対称性情報`・`ビーム相互作用`・結晶の欄・小数点がカンマのときの数値の欄)。結晶の欄では、B と U を切り替えると値を換算します。F1 は、プログラムの表示言語のマニュアルを開きます。メッセージは、11 言語すべてに訳しました。

## v.4.465 (2026-10-26)

結晶の右クリックメニューに化学組成のウィンドウ (価数を使った酸化物・ハロゲン化物・硫化物への換算) を加え、原子量を CIAAW 2024 に更新しました。

- **化学組成**: `回折線/結晶情報` の結晶情報を右クリックして `化学組成の詳細` を選ぶと、元素ごとの重量%・原子%・規格化した原子数を表示し、価数を指定して酸化物・ハロゲン化物・硫化物に形式的に換算します (元素ごとの「Σ=0」を押すと、その元素の価数を、単位胞あたりの電荷の和が 0 になる値にします)。
- **原子量**: CIAAW 2024 の標準原子量にしました。占有率が 0 や負のサイトがあると、化学式・密度の計算がエラーになったり終わらなくなったりする不具合も直しました。
- **計算値 (修正)**: 同じ元素で占有率の違うサイトが続くと、先のサイトの散乱因子を使い回し、X 線と電子線の強度が誤っていました。点の間隔がそろわないプロファイルでは、スムージングが効いていませんでした。
- **結晶 (修正)**: 空間群が Pn3n と書かれた CIF・AMC ファイルを Pm-3m として開いていました (正しくは Pn-3n)。CIF の I2₁/a-3 も認識できませんでした。空間群の名前が分からない CIF は、番号で決めます。対称性詳細に「対称操作」「群の性質」「設定一覧」のタブが加わり、「群の関係...」のボタンで群の関係を開けます。結晶のデータベースの d 値での検索は、2 番目の d の許容誤差に 3 番目の値を使っていました。
- **ほかの修正**: 閉じると隠れるだけのウィンドウ (回折線/結晶情報・ピークフィッティング・状態方程式など) を一度開くと、Windows のシャットダウンや再起動のときに、PDIndexer がシャットダウンを妨げていると表示されていました。ピークフィッティングのウィンドウで保存した表の CSV をドロップして読み戻すと、`Split Pearson VII` のピークが `Split Pseudo Voigt` になっていました。使える反射が無いとき、2θ の較正のダイアログが操作できないまま残っていました。ダイアログで数を入れてすぐ Enter を押すと、前の値が使われていました。数値の欄は、上下の矢印キーで再び値を増減できます (v.4.461 で上下のボタンを替えてから効いていませんでした)。

## v.4.464 (2026-07-03)

arm64 の配布パッケージを加え、さまざまな不具合を直しました。

- **Windows on Arm**: Arm64 版の `PDIndexer-setup_arm64.msi` と `PDIndexer-v.<ver>_arm64.zip` を公開します。MSI には Arm64 版の .NET Desktop Runtime 10 が必要です (ZIP はランタイムを同梱)。更新の確認では、動いている版に合うインストーラーをダウンロードします。
- **11 言語**: メニュー・ウィンドウ・ツールチップと大半のメッセージを、英語・日本語・ドイツ語・フランス語・スペイン語・イタリア語・ロシア語・簡体字中国語・繁体字中国語・韓国語・ポルトガル語で使えます。`Language` メニューで選ぶと、確認の後に再起動します。8 つのウィンドウで切れていたラベルとボタンを広げました。
- **マニュアル**: `ヘルプ (web)` は、オンラインマニュアルを開きます (これまでは同梱の日本語の PDF を開き、英語では何も開きませんでした)。同梱の PDF のマニュアルはやめ、アルゴリズムの説明はオンラインマニュアルの付録に移しました。オンラインマニュアルもこれらの言語で読めます。PDIndexer の F1 と `ヘルプ (web)` は、日本語以外では英語の頁を開きます。

## v.4.463 (2026-06-25)

インストーラーを WiX に移行し、起動まわりと画像の扱いでリソースの解放を改善し、WinForms のデザイナーの不具合を直しました。

- **インストーラー**: WiX で作るようになりました。推奨のファイルは `PDIndexer-setup.msi` です。旧版の更新の確認からも更新できるよう、同じ中身の `PDIndexerSetup.msi` も公開します。ポータブル ZIP は `PDIndexer-v.<ver>.zip` になり、チェックサムのファイルは公開しなくなりました。
- **ビーム相互作用**: `回折線/結晶情報` の「散乱因子」のウィンドウを「ビーム相互作用」にしました。これまでの表は「反射」のタブになり、「散乱因子」「減衰・輸送」(X 線・電子線・中性子)「蛍光」のタブを加えました。同梱の xraylib 4.2.1 を使います。`回折線/結晶情報` に、平均Z (個数)・平均Z (質量)・平均A・原子数密度・電子数密度も出ます。
- **ヘルプ**: F1 で、使っているウィンドウのオンラインマニュアルの頁を開きます。タイトルバーに「(F1: ヘルプ)」と出します。
- **終了 (修正)**: PDIndexer を閉じるときに、メインウィンドウに表示中の画像のためにエラーが出ることがありました。結晶リストは既定値の項目を省いて保存するので、ファイルが小さくなりました。

## v.4.462 (2026-06-01)

ツールチップを更新し、配布形式の選択肢としてポータブル ZIP を加えました。

- **ポータブル ZIP**: インストール不要の Windows x64 用の ZIP で、.NET のランタイムを含みます。MSI を使えない PC 向けです。書き込めるフォルダーに展開して使います。設定はこれまでどおり AppData に保存します。ZIP 版では「アップデートをチェック」のメニューを出しません。更新するときは、新しい ZIP をダウンロードしてください。
- **ツールチップ**: メイン画面のメニュー・ツールバー、`プロファイル情報`・`状態方程式`・`連続分析`・`Cell Finder` の窓、`回折線/結晶情報` の大部分と対称性詳細に、英語と日本語のツールチップを加えました。メイン画面とピークフィッティングの窓には、日本語のツールチップを加えました (英語は以前からありました)。10 秒間表示します。
- **マクロエディタ**: 行番号、自動のインデント、ステータスバーの行と列の表示を加えました。保存していない変更はタイトルの `*` で示し、別のマクロに切り替えるときに保存するかを尋ねます。文法の誤りは行番号つきで示し、ステップ実行は `Stop` のボタンで中断できます。`Samples` で 10 個のサンプルマクロを表示の言語 (英語か日本語) で示します。IPAnalyzer から送るマクロには、IPAnalyzer v.3.978 以降が必要です。
- **対称性詳細と中性子の散乱長**: 対称性詳細の窓に、ITC (International Tables Vol. A) 風の対称要素と一般位置の図を加えました (BMP・EMF でコピーできます)。消滅則は数式で表示します。空間群 7 番の P 1 1 b の設定 (略号 Pb) で、対称操作が誤っていた (x, y+½, −z のところ −x, y, z+½) ため、等価な位置が誤っていました。中性子の散乱長を periodictable 2.1.0 の値にしたので、中性子の回折強度の計算値が変わることがあります。

## v.4.461 (2026-04-14)

マクロの API を、メイン画面 (FormMain) の WinForms のコントロールを直接使わず、公開プロパティを通して使うように作り直しました。ヘルプ (Help 属性) の誤字も直しました。

- **マクロ**: マクロエディタのヘルプの誤字を直し、説明を補いました (`PDI.Drawing.StartY` と `EndY` は上下を逆に説明していました)。`PDI.CrystalList.GetCellVolume` は結晶の数を返していました。選んだ結晶の単位胞の体積 (Å³) を返すようにしました。
- **IPAnalyzer からのマクロ**: 再び受け取れるようにしました (.NET 9 に移ってから、知らせなしに無視されていました)。この版が受け取れるのは IPAnalyzer v.3.977 からのマクロです。IPAnalyzer v.3.978 以降からは、PDIndexer v.4.462 以降で受け取ります。
- **数値の欄**: 上下のボタンを新しいボタンに替え、欄の高さに合わせて描くようにしました (上下の矢印キーでは値が変わらなくなり、v.4.465 で戻りました)。

## v.4.460 (2026-04-06)

インストーラーのパッケージを小さくしました。

- **高 DPI の表示**: 起動時のダイアログ (ライセンス・バージョン履歴・ヒントを表示するときも含む) の大きさと、波長の設定で X 線の元素を選ぶ欄の幅を、Windows の表示の拡大率に合わせるようにしました (これまでは画素数で決めていました)。

## v.4.459 (2026-03-17)

コード全体を最適化し、非推奨の構文を除きました。

- **回折線/結晶情報**: 「格子/対称性」タブで、格子定数を Å と nm で切り替えて表示できます。単位胞の体積は、Å³ に加えて nm³ でも表示します。「散乱因子」の窓でも、d を Å か nm で表示できます。
- **日本語のツールチップ**: `回折線/結晶情報` (名前・化学式・密度・体積の欄、「格子/対称性」「原子情報」のタブ)、波長の欄、横軸の設定の一部に加えました。

## それ以前の版

以下の 1 行の要約は、PDIndexer の `ヘルプ` ▸ `PDIndexerについて` に出るバージョン履歴と同じです。ver3.91 (2011 年 8 月) までは日本語、ver4.00 (2011 年 10 月) からは英語で書いています (原文のまま載せます)。

### 2025

- **ver4.458** (2025/12/12) Fixed bugs on program update and crystal database functions.
- **ver4.457** (2025/12/03) Added new horizontal axis units (centi-degree and milli-radian).
- **ver4.456** (2025/11/26) Fixed a minor bug.
- **ver4.455** (2025/11/20) Fixed a minor bug.
- **ver4.453** (2025/11/19) Added a new EOS for NaCl B1 (Skelton et al. 1984). The framework has been changed to .Net Desktop Runtime 10.0.
- **ver4.452** (2025/09/26) Fixed bugs on loading crystal database.
- **ver4.451** (2025/06/04) Fixed a minor bug on the 'Fitting Diffraction Peaks'. Crystal Database has been updated.

### 2024

- **ver4.450** (2024/12/07) Fixed a minor bug on the clipboard operation.
- **ver4.449** (2024/12/06) Fixed a minor bug when loading/saving the version number. (thx to Loïc Toraille-san)
- **ver4.448** (2024/12/03) Further bug fixes have been made regarding the decimal separator issue. (thx to Loïc Toraille-san)
- **ver4.447** (2024/12/02) The framework has been changed to .Net Desktop Runtime 9.0. Fixed bugs on decimal separator symbols (thx to Loïc Toraille-san, see github.com/seto77/PDIndexer/issues/2).
- **ver4.446** (2024/06/30) Fixed a bug where the app icon was not displayed. Updated the crystal database.

### 2023

- **ver4.445** (2023/12/06) Fixed bugs when loading \*.npd files (thx to Shibasaki-san).
- **ver4.443** (2023/11/27) The target framework has been changed to .Net Desktop Runtime 8.0. Fixed a minor bug (thx to Okazaki-san).
- **ver4.442** (2023/10/07) Update crystal database. Fixed minor bugs.
- **ver4.441** (2023/07/01) Fixed a bug on loading \*.pdi2 format files.
- **ver4.440** (2023/05/24) Improved registry read/write.The registry is cleared the first time this version is launched.
- **ver4.439** (2023/05/23) Fixed bugs on loading txt-format profiles.
- **ver4.438** (2023/05/18) Fixed a minor bug on loading edx profiles.
- **ver4.437** (2023/04/22) Fixed a problem where changes in horizontal axis units were not working. Changed the profile format to '\*.pdi2'.
- **ver4.436** (2023/03/18) Fixed minor bugs.
- **ver4.435** (2023/03/07) Fixed bugs on the 'Macro function'.
- **ver4.434** (2023/02/13) Improved 'Sequential Analysis'.
- **ver4.433** (2023/02/10) Improved 'Sequential Analysis'.
- **ver4.432** (2023/02/06) Fixed minor bugs on 'Sequential Analysis'.
- **ver4.431** (2023/01/31) Fixed minor bugs on 'Sequential Analysis'.
- **ver4.430** (2023/01/30) Fixed minor bugs on 'Sequential Analysis'.
- **ver4.428** (2023/01/27) Fixed minor bugs on 'Sequential Analysis'.
- **ver4.427** (2023/01/26) Fixed minor bugs on 'Sequential Analysis'.
- **ver4.426** (2023/01/25) Improved peak fitting accuracy.
- **ver4.425** (2023/01/24) Fixed bugs on 'Fitting peaks'.
- **ver4.424** (2023/01/20) Improved 'Fitting peaks'. Fixed design bugs on Japanese mode.
- **ver4.423** (2023/01/19) Improved macro functions. Improved 'Sequential Analysis'
- **ver4.421** (2023/01/18) Fixed a minor bug on 'Fitting Diffraction Peaks'.
- **ver4.420** (2023/01/07) Improved 'Sequential Analysis'.
- **ver4.418** (2023/01/06) Improved 'Sequential Analysis' (former 'Stress Analysis').

### 2022

- **ver4.416** (2022/12/08) Fixed a minor bug in loading CIF files.
- **ver4.415** (2022/11/30) Fixed a minor bug in 'Crystal Database' function.
- **ver4.414** (2022/11/28) Fixed a minor bug.
- **ver4.413** (2022/11/16) Target framework has been changed to .Net Desktop Runtime 7.0.
- **ver4.412** (2022/06/30) Added a new EOS for Pb (Strässle et al., 2014).
- **ver4.411** (2022/06/22) Fixed a bug related to multiplicity calculations for point group -3 (hexagonal setting).
- **ver4.410** (2022/06/21) Improved: Support for \*.xy file.
- **ver4.409** (2022/06/17) Improved decoding of CIF files.
- **ver4.408** (2022/06/16) Fixed an issue where Wykoff positions were incorrectly displayed in some space groups. Support for CIF containing "D" (deuterium)
- **ver4.407** (2022/04/19) Fixed a minor bug on loading \*.npd, \*.rpt, and \*.xbm files.

### 2021

- **ver4.406** (2021/12/15) Renewed the crystal database.
- **ver4.405** (2021/11/12) Target framework is changed to .Net 6.0.
- **ver4.404** (2021/10/15) Fixed minor bugs on the Macro function.
- **ver4.403** (2021/07/28) Fixed a minor bug when loading CSV file. Renewed AMCSD database.
- **ver4.402** (2021/07/09) Fixed a minor bug when fitting peaks.
- **ver4.401** (2021/07/06) Fixed a minor bug when loading MPLOT FILE files.
- **ver4.400** (2021/07/05) Fixed a minor bug when loading gsa files.
- **ver4.399** (2021/07/02) Target framework is changed to .Net 5.0. Added new EOSs (Fratanduono+ 2021).
- **ver4.398** (2021/05/13) Fixed a bug on loading 'NPD' format files.
- **ver4.397** (2021/05/01) Fixed minor bugs and improved computation speed on 'Stress Analysis'.
- **ver4.396** (2021/04/04) Fixed a minor bug on the recent update.
- **ver4.395** (2021/04/04) Improved loading of multiple-EDX.  Added EOSs of molybdenum.

### 2020

- **ver4.394** (2020/12/02) Fixed a GUI bug. Added the option: 'Save the crystal list when closing'
- **ver4.393** (2020/12/01) Fixed a minor bug when loading crystal list.
- **ver4.392** (2020/10/22) Added: 3rd order Vinet equation to the EOS function.
- **ver4.391** (2020/10/17) Improved: Macro functions.
- **ver4.390** (2020/10/16) Improved: Speed up drawing profiles. Added: New macro functions.
- **ver4.388** (2020/10/15) Added new EOS formulae (4th BM, AP2, Keane).
- **ver4.387** (2020/10/14) Added three EOS for Re (Thank you, Dr. Sakai), and fixed minor bugs.
- **ver4.386** (2020/09/04) Fixed minor bugs. Thank you, Dr. Farla!
- **ver4.385** (2020/09/03) Fixed minor bugs.
- **ver4.384** (2020/07/30) Added the AMCSD crystal database to 'Crystal Parameter' window.
- **ver4.383** (2020/05/01) Fixed GUIs.
- **ver4.382** (2020/04/26) Fixed a problem on loading Neutron TOF data.
- **ver4.381** (2020/03/27) Refixed a bug on loading multiple profiles.
- **ver4.380** (2020/03/22) Fixed a bug on loading multiple profiles.
- **ver4.379** (2020/03/03) Fixed a minor bug on distribution problem.
- **ver4.378** (2020/03/01) Changed: Download site is changed to GitHub.

### 2019

- **ver4.377** (2019/11/08) Fixed a minor bug on 'Fitting Diffraction Peaks'.
- **ver4.376** (2019/11/07) Minor improvements when loading nxs format.
- **ver4.375** (2019/10/06) Improved. nxs format is available.
- **ver4.367** (2019/06/11) Minor improvements.
- **ver4.365** (2019/06/10) Minor improvements.
- **ver4.364** (2019/05/21) Fixed minor bugs.
- **ver4.362** (2019/04/10) Changed the installer. ClickOnce version will be not maintained in the future.
- **ver4.351** (2019/03/21) Minor improvement.
- **ver4.350** (2019/03/19) Fixed a bug on loading irregular space groups.
- **ver4.349** (2019/03/18) Added an option when exporting profiles.
- **ver4.348** (2019/02/20) Changed .Net framework version to 4.7.2.

### 2018

- **ver4.347** (2018/12/20) Fixed minor bugs.
- **ver4.346** (2018/11/20) Modified some inconsistencies.
- **ver4.345** (2018/10/29) Fixed a minor bug.
- **ver4.344** (2018/10/21) Renewed libraries.
- **ver4.343** (2018/02/21) Fixed a minor bug.
- **ver4.342** (2018/01/26) Improved a compatibility of CSV file format.

### 2017

- **ver4.341** (2017/11/27) Fixed a minor bug.
- **ver4.34** (2017/11/18) Added a new function '2 theta offset' in 'Profile parameter' form. It is designed for Bragg-Brentano diffractmetry, and possible to calibrate the offset parameters using internal standard.
- **ver4.329** (2017/11/17) Moved 'Remove K\_Alpha2' option to the 'Profile parameter' form.

### 2016

- **ver4.328** (2016/12/04) Fixed a minor bug.
- **ver4.327** (2016/12/02) Fixed a digit separator (, or .) problem.
- **ver4.326** (2016/11/29) Fixed a digit separator (, or .) problem.
- **ver4.325** (2016/11/28) Minor improvements.
- **ver4.324** (2016/11/25) Minor improvements.
- **ver4.323** (2016/11/17) Minor improvements.
- **ver4.322** (2016/11/11) Added a shortcut key of Ctrl + Alt + Space, which changes a checked state of a selected plane in 'FormFitting'.
- **ver4.321** (2016/11/07) Added a shortcut key of Ctrl + Shift + Space, which changes a checked state of a selected crystal.
- **ver4.32** (2016/06/15) Improved to read a '\*.xbm' (XRayBinFile) files. Fixed minor bugs.
- **ver4.316** (2016/06/13) Fixed minor bugs.

### 2015

- **ver4.315** (2015/12/23) Fixed a bugs on initial loading.
- **ver4.314** (2015/12/21) Added: Initializing steps are displayed.
- **ver4.313** (2015/12/18) Fixed a minor bug on input form for rhombohedral settings.
- **ver4.312** (2015/12/11) Fixed a minor bug on Wyckoff position.
- **ver4.312** (2015/12/09) Fixed minor bugs.
- **ver4.311** (2015/11/30) Fixed minor bugs.
- **ver4.31** (2015/10/31) Added: EOS of MgO (Tange+ 2009) and Pt, Au (Yokoo+ 2009).
- **ver4.306** (2015/08/28) Fixed a minor bug.
- **ver4.305** (2015/03/18) Fixed a bug about the calculation of Debye-Waller factor
- **ver4.304** (2015/03/06) Fixed: a bug on editing monoclinic crystal. (thx Niwa-san)
- **ver4.303** (2015/03/04) Improved macro functions.
- **ver4.302** (2015/03/02) Improved macro functions.
- **ver4.301** (2015/01/25) Fixed: a minor bug on an initial loading for ZIP version.

### 2014

- **ver4.30** (2014/12/26) Added macro functions.
- **ver4.297** (2014/12/03) Fixed a minor bugs on the clipboard operation.
- **ver4.296** (2014/11/20) Fixed bugs on the refinements of cell constants for triclinic symmetry.
- **ver4.295** (2014/11/14) Fixed minor bugs.
- **ver4.294** (2014/11/10) Fixed minor bugs.
- **ver4.293** (2014/11/08) Fixed a minor bug on UI. Added blinking mode, by right double clicks on crystal list
- **ver4.292** (2014/10/28) Added: EOS of NaCl B1 (Matsui et al 2012) and NaCl B2 (Ueda et al. 2008).
- **ver4.291** (2014/10/08) Fixed minor bugs.
- **ver4.29** (2014/10/06) Improved: possible to receive multi profiles from IPAnalyzer
- **ver4.28** (2014/05/15) Improved: 'Fitting parameter' design. Fixed: load error on neutron TOF data format.
- **ver4.273** (2014/02/13) Fixed minor bugs.
- **ver4.272** (2014/02/12) Fixed minor bugs.
- **ver4.271** (2014/01/31) Fixed minor bugs.
- **ver4.27** (2014/01/30) Added: Unit q (wavenumber) has been available as horizontal axis units.

### 2013

- **ver4.264** (2013/12/26) Fixed minor bugs.
- **ver4.263** (2013/12/25) Fixed minor bugs.
- **ver4.262** (2013/12/17) Improved: Language option.
- **ver4.261** (2013/11/10) Fixed a minor bug when profile reading
- **ver4.26** (2013/11/10) Added: Comment option for profiles. A button which checks/unchecks all profiles
- **ver4.255** (2013/11/10) Fixed a bug on design.
- **ver4.254** (2013/11/06) Fixed minor bug on a clipboard operation.
- **ver4.253** (2013/10/01) Fixed minor bug on an FFT calculation.
- **ver4.252** (2013/09/30) Fixed minor bug on form designs.
- **ver4.251** (2013/07/15) Fixed minor bug on CIF file conversion.
- **ver4.25** (2013/06/14) Added: EOS of NaCl (B2) (Sakai et al. 2011) and Pt (Matsui et al., 2009) into 'EOS form'.
- **ver4.242** (2013/03/11) Fixed small bug.
- **ver4.241** (2013/02/26) Changed address of help page.
- **ver4.24** (2013/02/25) Added: Update check function.
- **ver4.23** (2013/02/21) Added: CIF file export function
- **ver4.22** (2013/02/09) Improved: GSAS export function
- **ver4.21** (2013/01/25) Improved: speed of bandpass function
- **ver4.20** (2013/01/23) Added: Remove Kalpha2 function
- **ver4.19** (2013/01/07) Added 'Mask and Interpolation' function, and 'Remove diffraction peaks' function.

### 2012

- **ver4.184** (2012/12/27) Fixed minor bugs.
- **ver4.183** (2012/12/05) Fixed minor bugs.
- **ver4.182** (2012/11/29) Fixed bugs about 'Profile Operation'.
- **ver4.181** (2012/11/28) Fixed: many minor bugs.
- **ver4.18** (2012/11/26) Added: Algebraic operation of profile(s). Fixed many bugs.
- **ver4.17** (2012/11/25) Improved: Appearance of profile list box, bug fixed: zoom out behabiour.
- **ver4.161** (2012/11/12) Improved: Appearance of vertical and horizontal unit.
- **ver4.16** (2012/07/18) Added: A function to shift x-axis.
- **ver4.15** (2012/06/29) Added: Error bar option.
- **ver4.141** (2012/06/29) Fixed A tiny bug .
- **ver4.14** (2012/06/28) Added: Export GSAS-ESD format function.
- **ver4.131** (2012/06/28) Fixed: problems when reading CIF files.
- **ver4.13** (2012/05/23) Added: Logarithm intensity mode.
- **ver4.12** (2012/05/22) Added: Conunts per second mode for vertical axis.

### 2011

- **ver4.11** (2011/12/25) Fixed: a multiplicity calculation for trigonal symmetry was corrected.
- **ver4.1** (2011/11/15) Improved: color of diffraction peaks is shown next to the crystal name.
- **ver4.02** (2011/11/14) Fixed: infinite loop error on EOS calculation and diffraction peak error of flexible crystal mode (thanks motty).
- **ver4.01** (2011/10/31) Fixed: crystal control design in Japanese mode (thanks riko).
- **ver4.00** (2011/10/21) Added language option (English/Japanese).
- **ver3.91** (2011/08/21) 横軸を角度にすると回折線の位置が表示できなかったバグを修正 (大藤さんに感謝)
- **ver3.90** (2011/07/22) 中性子回折強度の計算を導入。横軸の設定が大きく変わっていますので、バグがありましたらご連絡ください。
- **ver3.82** (2011/07/04) 「Crystal information」中の「Detailed Information」の機能が充実しました。
- **ver3.815** (2011/03/23) FormFittingで初期半値幅が反映されないバグを修正
- **ver3.814** (2011/03/22) 一部のCIFファイルなどで「.66667」などと記載されている場合に「2/3」と読み替えるように内部仕様を変更
- **ver3.813** (2011/03/16) 点群6/mに属する結晶の多重度の計算ミスを修正
- **ver3.812** (2011/01/19) 日本語名を含んだファイルを読み込んだとき、不具合で強制終了することがあったのを修正。文字化け自体は直ってません。

### 2010

- **ver3.811** (2010/12/08) FormEOS周りの動作を改良。MainForm側でチェックした結晶のみ表示するようにしました。
- **ver3.81** (2010/12/06) IPAnalyzerからUnrolled Imageを受け取って表示することができるようになりました。。
- **ver3.80** (2010/11/08) 初回起動時にバックグラウンドでネイティブコードを生成するように変更。二回目以降の起動が早くなります。
- **ver3.701** (2010/11/08) 三斜晶系の対称性をうまく設定できない問題を修正
- **ver3.7** (2010/11/07) 起動を高速化
- **ver3.68** (2010/05/09) IPAnalyzerからのRadialPatternデータ受信にとりあえず対応。今後もう少し必要な機能を実装する予定
- **ver3.674** (2010/04/18) IPAnalyzerからLPO(セクター)データを受信時、最後に一括して受け取るように仕様を変更。たぶん遅いPCでも安定して受け取れるはずです。
- **ver3.673** (2010/04/05) Stress解析の機能を改良. Nishihara et al. (2009)を参考にSinghの公式をフィッティング. 細かい解説は後日
- **ver3.672** (2010/04/01) Stress解析の機能を改良. フィッティングの都度、格子定数を最適化して、ピークを逃さない(?)ようにした。
- **ver3.671** (2010/03/31) Stress解析の機能を改良. FWHMや強度も出力するようにしました。
- **ver3.67** (2010/03/31) Stress解析の機能を付けてみました。CTRL+SHIFT+Sで起動できますが、まだテスト中です。
- **ver3.66** (2010/03/28) レジストリの削除機能を追加(Optionの中です). & LPOのデータがうまく受け取れなかった問題を修正
- **ver3.65** (2010/03/03) AtomicPositionFinderなる機能を実装しつつあります。まだまだ不完全ですが取りあえず。
- **ver3.64** (2010/01/25) NPD(Nippon high Pressure Data Format)形式を読み込めるように改良しました。

### 2009

- **ver3.63** (2009/12/28) 回折強度の計算がおかしいところがあったので修正
- **ver3.62** (2009/10/26) FormFittingで結晶が選択できなかったバグを修正＆FormFittingで、共通のSearchRange,FWHMを設定できるように変更しました
- **ver3.61** (2009/10/20) 菱面晶系の指数をきちんと計算できるようにしました。＆ cubicで 001 ではなく 100 のように hの指数が最大になるように表示を変更
- **ver3.61** (2009/09/24) Metafileの保存時、背景色が反映していなかったバグを修正 & 背景色などを記憶するようにした
- **ver3.60** (2009/09/17) 結晶リスト読み込み時にチェックを反映していなかったバグを修正 & 特性X線の元素、ラインを充実 (長迫さんありがとうございます。)
- **ver3.59** (2009/09/03) 64bit OS に対応しました。
- **ver3.58** (2009/08/19) VinetのEOSを利用できるようにしました。
- **ver3.57** (2009/08/18) 結晶ごとにEOSを利用できるようにしました。
- **ver3.56** (2009/08/03) Scalable Intensityがチェックされているとき、回折強度が表示されないことがあったバグを修正
- **ver3.55** (2009/07/23) MainFormとFormFittingでの結晶選択の同期がうまくいっていなかったバグを修正
- **ver3.54** (2009/07/06) CSManagerから結晶情報をインポートできなかったバグを修正 (ひとみちゃん、ありがとう。)
- **ver3.53** (2009/03/12) All Clearが効かなかったバグ、予約結晶(青ラベルと赤ラベル)が消せてしまったバグを修正。
- **ver3.52** (2009/03/11) Print時にラベルの位置などを選択できるようにしました。
- **ver3.51** (2009/03/10) CIFファイルのインポート時の不具合を修正+細かいバグ修正 (長迫さん、ありがとうございます。)
- **ver3.50** (2009/02/27) EOSにAr(Jephcoat)追加したが、あまり自信がない。
- **ver3.49** (2009/02/23) 結晶リスト周りを大幅に変更。EOSにAr(Ross et al.),Re(Zha et al.)を追加。その他、変更多数。

### 2008

- **ver3.48** (2008/10/29) 範囲外の回折ピークが表示されないように修正。& 温度因子を一括して0に戻す機能を追加
- **ver3.47** (2008/09/13) データ読み込み部分を修正。　プロファイル表示で線が途切れることがあったのを修正。
- **ver3.46** (2008/07/06) d値のリストから格子定数を推定する機能 CellFinderをつけました。まだまだ発展途上です。
- **ver3.45** (2008/06/20) 作者異動にともない、連絡先など変更
- **ver3.44** (2008/04/29) 初期結晶ファイル中のSiO2 (CaCl2構造)の格子定数が間違っていたのを修正しました。
- **ver3.43** (2008/04/27) 印刷時に左上に出力プロファイル名を印刷するようにしました。
- **ver3.42** (2008/04/22) 読み込む/書き込む時に結晶を選択できるようにした。最初の6個の結晶はEOS予約済みで常にチェック状態。 & 原子リストボックスで右クリックすると原子の等価位置を表示。
- **ver3.41** (2008/04/04) 点群4,-4,4/mに属する対称性のときの面の等価性判定ルーチンにバグがあったのを修正。
- **ver3.40** (2008/02/27) ファイルを正常に読み込めないバグを修正
- **ver3.39** (2008/02/24) X線回折強度計算を少しだけ高速化
- **ver3.38** (2008/02/11) 他ソフトとの連携を強化
- **ver3.37** (2008/02/07) プロファイルの線の太さを変えられるようにしました。「Profile Setting」から変更できます。
- **ver3.36** (2008/02/06) EMF(Enhanced windows MetaFile)形式で保存できるようにしました。各種ドロー系ソフトで読み込み可能(なはず)です。
- **ver3.35** (2008/01/25) 起動時にツールチップを追加。細かいバグ修正
- **ver3.34** (2008/01/24) 画面のデザインがおかしかったのを修正
- **ver3.33** (2008/01/22) 前回開いたディレクトリを記憶できるようにしました。
- **ver3.32** (2008/01/21) 発行元を変更しました
- **ver3.31** (2008/01/19) アイコンボタンを付けてみました
- **ver3.30** (2008/01/15) デザイン若干変更
- **ver3.29** (2008/01/07) 内部形式を変更 + 格子定数、原子位置の誤差に対応

### 2007

- **ver3.28** (2007/12/20) CSVで出力機能を追加。ファイルメニューから。
- **ver3.27** (2007/12/08) 電子線の波長計算に対応
- **ver3.26** (2007/12/07) 保存に関するバグを修正。プロファイルの拡大を右ドラッグに変更。
- **ver3.25** (2007/12/07) 軸変換にともなうバグを修正
- **ver3.24** (2007/12/06) 複数プロファイルの保存、読み込みに対応しました。
- **ver3.23** (2007/12/05) 大幅に更新。EDX(gennie)に対応。横軸を角度,エネルギー,d値(面間隔)に相互変換できるようにしました。
- **ver3.22** (2007/11/25) 結晶を選択したときにまれに起こる例外に対処。Crystal Parameterの画面が一部見えにくいバグ修正
- **ver3.21** (2007/11/16) Fitting Diffraction Peaksでフィッティング結果をクリップボードにコピーする機能を追加
- **ver3.20** (2007/11/14) 若干デザイン変更
- **ver3.19** (2007/10/27) 共通フォーム&コントロールの部分を分離しDLL化した
- **ver3.18** (2007/10/08) ファイル監視&自動読み込み機能を追加 (Optionから)
- **ver3.17** (2007/09/17) 回折強度比の表示がおかしかったのを改良
- **ver3.16** (2007/08/16) 回折強度の計算がおかしかったのを改良
- **ver3.15** (2007/08/10) バッググラウンド自動検索ののバグを改善
- **ver3.14** (2007/07/11) 選択した結晶・面の回折線の表示するところのバグを改善
- **ver3.13** (2007/07/05) 結晶軸の計算のバグを修正
- **ver3.12** (2007/06/22) ホームページアドレス変更
- **ver3.11** (2007/06/21) 初期配布ファイルの原子色の設定に問題があったのを修正
- **ver3.10** (2007/06/20) Drag&Drop機能がうまく動いていなかったのを修正 + 細かいバグ修正
- **ver3.09** (2007/06/19) CIF,AMC形式のデータをインポートできるようにしました。ファイルメニューから使えます。
- **ver3.08** (2007/06/15) キーボードショートカット機能をつけました。メインフォーム下部に表記。
- **ver3.07** (2007/06/10) ラウエ群m3のときに多重度計算がおかしかったバグを修正
- **ver3.06** (2007/06/06) Drag&Dropでプロファイルデータ、Crysltalリストデータを受け取れるようにした。
- **ver3.05** (2007/06/06) 初期結晶リストを変更&拡充。 & EOSのデザイン変更
- **ver3.04** (2007/06/04) マルチプロファイル時の表示のバグを修正
- **ver3.03** (2007/06/03) 回折線が消えてしまうバグを修正
- **ver3.02** (2007/05/25) FormCrystalの外観変更
- **ver3.02** (2007/04/09) 横軸(HorizontalAxis)の動作のバグ修正＆改良
- **ver3.01** (2007/03/19) 正方晶系時の格子定数フィッティングのバグ修正
- **ver3.00** (2007/02/28) 等価ではないが面間隔が等しくなる面の強度計算を正確に行えるようにしました。
- **ver2.99** (2007/02/16) 若干、対称性・結晶構造関係の計算が速くなりました
- **ver2.98** (2007/02/07) ↓の機能がうまく動いていなかったバグを修正
- **ver2.97** (2007/02/06) 前回起動時のフォームサイズ・位置や、波長・カメラ長といったパラメータを再現。
- **ver2.96** (2007/02/05) Crystal Dataを正常に読み込めなかったバグを修正。& 起動を高速化しました。
- **ver2.95** (2007/02/03) プログラムの署名が期限切れになったため再発行しました。
- **ver2.94** (2007/01/22) Database機能を分離し別ソフト(CSManager)として公開しました。
- **ver2.93** (2007/01/17) 横軸を2θ以外にもd-spacing, lengthで表示できるようにした。
- **ver2.92** (2007/01/15) Profile の強度ノーマライズを出来るようにした。

### 2006

- **ver2.91** (2006/12/14) メイン画面の各コントロールをスプリットコンテナにした。
- **ver2.90** (2006/12/09) フィッティング関数にSplit Pseudo Voigtを導入しました。
- **ver2.82** (2006/11/28) マウスカーソルの表示を変更 & 真ん中ボタンドラッグで平行移動できるようにしました。
- **ver2.81** (2006/11/27) FittingParameterでConfirm時にExcelに貼付可能なデータをクリップボードにコピーします。
- **ver2.80** (2006/11/26) EOSを拡充しました。NaCl\_B1(Brown 99)やAu(Tsuchiya 03)など。起動が重いな。
- **ver2.71** (2006/11/23) Fittingの収束性を向上させました。若干速度は落ちます。
- **ver2.70** (2006/11/19) Fitting関数にPearsonIV(対称/非対称)を導入しました。数学がむずかった。。。
- **ver2.64** (2006/11/14) FittingParameterに半値幅などを表示するようにしました。
- **ver2.63** (2006/11/12) ピーク分離モードで結晶間での分離を可能にしました。
- **ver2.62** (2006/11/05) PseudoVoigtフィッティング改良　かなり収束性が良くなりました。
- **ver2.61** (2006/11/03) FittingParameterで格子定数の誤差を計算できるようにしました
- **ver2.60** (2006/11/02) データベースまわりを更新 + ピーク分離フィッティング機能追加(これは重い！)
- **ver2.57** (2006/11/01) FittingParameterまわりをさらにバグ修正　良く分からん･･･
- **ver2.56** (2006/10/31) FittingParameterまわりを改良&バグ修正　直ったのか！？
- **ver2.55** (2006/10/12) CrystalParameterとProfileSettingのまわりのバグを修正
- **ver2.54** (2006/09/11) 強度とd値を逆に表示していたのを修正
- **ver2.53** (2006/09/08) Profileを削除できないバグを修正
- **ver2.52** (2006/07/13) CrystalParameterのあたりを修正
- **ver2.51** (2006/06/04) BackGroundの自動減算機能を改良
- **ver2.50** (2006/05/12) GUI変更(すっきりしたかな？), BackGroundの自動減算機能を追加
- **ver2.41** (2006/04/24) フィッティング周りの改善, SinmpleSearchの表示改善
- **ver2.40** (2006/04/10) 強度比から結晶の体積比を求める機能追加(吸収補正はまだ)
- **ver2.30** (2006/04/08) PseudoVoigtフィッティングの速度改善
- **ver2.20** (2006/04/??) 多くのバグフィックス　＋　パターンファイルの自動認識機能追加
- **ver2.10** (2006/04/??) ClickOnceによる自動更新機能追加　＋　データベース機能(とりあえず）
- **ver2.00** (2006/01/01) Multi Pattern Mode追加、IPAnalyzerとの連携機能追加

### 2005

- **ver1.20** (2005/07/??) 回折強度計算機能追加
- **ver1.00** (2005/06/??) とりあえず動くものをつくる
