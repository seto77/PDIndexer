<!-- 260601Cl: migrated from legacy docx + yseto.net web manual -->
# Perfis de difração

Esta página descreve os próprios "dados de perfil" (o conjunto de dados medido) que o PDIndexer manipula, e como carregá-los, exibi-los e exportá-los. O processamento aplicado após o carregamento — suavização, subtração de fundo e assim por diante — é feito na janela [Parâmetros do perfil](4-profile-parameter.md). Para a lista completa de extensões de arquivo suportadas, consulte [Formatos de arquivo](appendix/file-formats.md).

![Janela principal do PDIndexer com um perfil no centro e as listas de perfis e de cristais à direita.](../assets/cap-pt-auto/FormMain.png)

## O que é um perfil

Um perfil é um conjunto de dados unidimensional de "eixo horizontal vs. intensidade" obtido de uma medição de difração de pó. O eixo horizontal é expresso de uma das seguintes formas, dependendo da geometria de medição:

- \( 2\theta \) (ângulo de difração) para difração de dispersão angular (difração de raios X comum)
- Energia para medições de dispersão de energia (raios X brancos, detecção por SSD)
- Tempo de voo para o método de tempo de voo de nêutrons (TOF)
- Em todos os casos, os dados também podem ser tratados internamente após a conversão para o espaçamento de rede \( d \) ou o vetor de espalhamento \( q \)

O eixo vertical é a intensidade de difração, que pode ser mostrada como `Contagens brutas` ou como contagens divididas pelo tempo de exposição em segundos (`Contagens por passo (CPS)`), em escala linear ou logarítmica (consulte `Eixo vertical` na página [Janela principal](1-main-window.md)). O eixo de energia dos nêutrons está indisponível no momento porque a conversão está incorreta. Use TOF ou d.

## Formatos de entrada suportados

`Arquivo` ▸ `Ler perfil(is)` carrega o formato nativo do PDIndexer, bem como a saída de outros programas e formatos de texto genéricos.

| Extensão | Conteúdo |
| --- | --- |
| `pdi` / `pdi2` | Formato de perfil nativo do PDIndexer (inclui configurações de eixo e informações de processamento) |
| `csv` | Saída do WinPIP (separado por vírgula) |
| `chi` | Saída do Fit2D |
| `tsv` | Texto separado por tabulação |
| `ras` | Formato Rigaku (RAS) |
| `nxs` | Formato NeXus |
| `npd` / `xbm` / `rpt` (`rpf`) | Dados brutos de SSD (detector de estado sólido) |
| Outro texto | Qualquer texto de duas colunas de ângulo (ou valor d)–intensidade é geralmente legível |

!!! note "Leitura de texto genérico"
    Arquivos armazenados como texto de ângulo–intensidade geralmente podem ser lidos mesmo que não sejam um dos formatos padrão acima. Se o tipo de eixo horizontal ou o comprimento de onda/energia não puder ser determinado, especifique-os na caixa de diálogo `Conversor de dados` descrita abaixo.

A especificação detalhada de cada formato está reunida em [Formatos de arquivo](appendix/file-formats.md).

## Como carregar

Os perfis podem ser carregados de várias maneiras.

- **Menu** — `Arquivo` ▸ `Ler perfil(is)`. Vários arquivos podem ser selecionados de uma só vez.
- **Arrastar e soltar** — Solte arquivos do Explorer na janela principal.
- **Watch Clipboard** — Quando `Opções` ▸ `Monitorar área de transferência` está ativado, perfis/cristais copiados de outros aplicativos (por exemplo, IPAnalyzer ou CSManager) são importados automaticamente.
- **Watch File** — Quando `Opções` ▸ `Monitorar arquivo` está ativado e uma pasta é escolhida com `Definir diretório a monitorar`, os arquivos de perfil `pdi` recém-criados nessa pasta são lidos automaticamente. Isso é conveniente para a exibição em tempo real durante uma medição contínua.

!!! tip "Alinhar o eixo horizontal automaticamente"
    Marcar `Após ler o perfil, alterar o eixo horizontal` faz com que a exibição do eixo horizontal mude para corresponder ao perfil recém-carregado imediatamente após sua leitura.

## Modo Single Profile vs. Multi Profiles

Alterne o modo de exibição com `Perfil único/múltiplo` no lado direito da janela principal.

- `Perfil único` — Carregar um novo perfil substitui os dados anteriores; apenas um perfil é mostrado de cada vez.
- `Múltiplos perfis` — Os perfis carregados são sobrepostos. Use `Incremento de intensidade por perfil` para deslocar levemente a intensidade de cada perfil, de modo que várias curvas fiquem mais fáceis de distinguir. Ativar `Change automatically color` atribui automaticamente uma cor de desenho a cada perfil.

## Lista de verificação de perfis

A lista `Perfil` no lado direito da janela principal mostra todos os perfis carregados.

- Apenas os perfis marcados são desenhados no visualizador central. Use `Marcar/Desmarcar todos` para alterná-los todos de uma vez.
- Clique na coluna `Cor` para alterar a cor de desenho de cada perfil.
- Reordene as entradas na lista para ajustar a ordem de desenho da sobreposição.
- A lista fica desativada no modo `Perfil único` e mostra vários perfis no modo `Múltiplos perfis`.

Configurações de perfil mais detalhadas (nome, estilo de linha, suavização, subtração de fundo, correção de eixo, operações de perfil e assim por diante) são feitas na janela [Parâmetros do perfil](4-profile-parameter.md), aberta ao marcar a caixa de seleção `Parâmetro de perfil` abaixo da lista.

## Caixa de diálogo Data Converter

Quando você carrega um arquivo de texto genérico cujo tipo de eixo horizontal não pode ser determinado, ou dados brutos de SSD (dispersão de energia), a caixa de diálogo `Conversor de dados` abre para que você possa especificar o eixo horizontal dos dados que estão sendo lidos e seus parâmetros associados.

![Caixa de diálogo Data Converter com configurações de eixo horizontal, tempo de exposição e opções de EDX.](../assets/cap-pt-auto/FormDataConverter.png)

A caixa de diálogo define os seguintes itens.

| Item | Conteúdo |
| --- | --- |
| Configuração do eixo horizontal | Especifique o tipo de eixo horizontal dos dados (comprimento de onda/energia de raios X, 2θ, comprimento/ângulo de TOF de nêutrons, etc.) e os parâmetros de fonte correspondentes. |
| `Tempo de exposição (por passo)` | Tempo de exposição (medição) por passo de dados, em segundos. É usado para a conversão de CPS; valores ≤ 0 são tratados como 1. |
| `Deconvolução` | A remoção de Kα2 foi movida para o formulário [Parâmetros do perfil](4-profile-parameter.md). Para removê-la, selecione Kα1 como a fonte de raios X. |
| `Corte de baixa energia` em `Para dados de SSD` | Descarta o lado de baixa energia do espectro de EDX abaixo do limiar (eV) à direita. |

Quando o tipo de eixo horizontal é de dispersão de energia (raios X brancos, EDX), insira os coeficientes de calibração de energia de `E = a₀ + a₁ n + a₂ n²` (E: energia em eV, n: número do canal) para converter os números de canal em energia. Clique em `OK` para aplicar as configurações e converter os dados, ou em `Cancelar` para abortar a importação. Para `nxs`, os coeficientes são definidos separadamente para cada detector. Tanto os coeficientes quanto o limite de corte de baixa energia têm o eV como referência, independentemente da unidade exibida. O número do detector (por exemplo, `ch00`) é acrescentado ao nome de cada perfil importado.

Você também pode obter os coeficientes de `nxs` de um arquivo de texto com o histórico das calibrações. Clique em `Histórico de calibração…` e selecione uma entrada. O formato do arquivo é mostrado a seguir. Na coluna `Histórico`, selecione qual detector do histórico (`d1`, `d2`, …) corresponde a cada detector da medição (`ch00`, `ch01`, …). Inicialmente, `d2` está atribuído a `ch00` e `d1` a `ch01`; sua seleção é lembrada. O texto após `#` ou `;` é um comentário. Se uma única linha não puder ser lida, o arquivo inteiro será descartado.

```text
[May 2025]
a0_d1 = 12.0
a1_d1 = 40.15
a2_d1 = -7.2E-06
```

## Exportação de perfis

- `Arquivo` ▸ `Salvar perfil(is)` — Salva todos os perfis carregados no formato nativo `pdi2` do PDIndexer. As configurações de eixo e as informações de processamento são preservadas.
- `Arquivo` ▸ `Exportar o(s) perfil(is) selecionado(s)` — Exporta perfis em um dos seguintes formatos:
  - `como arquivo CSV (valores separados por vírgula)` — Salva os perfis marcados como valores separados por vírgula (X, Y), todos juntos em um único arquivo ou um arquivo por perfil. Depois de escolher o destino, responda `Yes` para juntá-los ou `No` para salvá-los separadamente. X é a coordenada do eixo horizontal exibido. Os números sempre usam `.` como separador decimal, independentemente das configurações regionais. Quando o eixo de intensidade é logarítmico, você pode exportar as intensidades em escala linear (padrão) ou os valores exibidos (log10). Ao salvar um arquivo por perfil, o programa pede uma única confirmação antes de sobrescrever os arquivos de mesmo nome.
  - `como arquivo TSV (valores separados por tabulação)` — Salva o mesmo conteúdo com separação por tabulação.
  - `como arquivo GSAS` — Grava o perfil selecionado no formato de dados GSAS (Rietveld). A exportação só é possível quando o eixo horizontal é 2θ ou TOF de nêutrons. A intensidade é gravada em escala linear e o TOF em µs. Se não houver erros medidos e algum ponto tiver intensidade negativa, o arquivo não será gravado. Para os pontos sem erro medido, o erro gravado é √I para contagens e √(I/T) para CPS (T é o tempo de exposição por passo).

!!! note "Salvar a figura"
    Para salvar a figura renderizada em vez dos dados de perfil, use `Arquivo` ▸ `Copiar para a área de transferência` ou `Arquivo` ▸ `Salvar como Metafile` (EMF). EMF é um formato vetorial que pode ser importado no PowerPoint e no Word.
