<!-- 261201Cl added -->
# Busca de fases

![Busca de fases](../assets/cap-pt-manual/FormPhaseFinder.png)

A Busca de fases procura no banco de dados (AMCSD e, opcionalmente, COD) os cristais que explicam os picos de um perfil e os lista a partir do mais provável. Ao selecionar um candidato, suas linhas de difração são sobrepostas ao perfil, de modo que é possível conferi-lo antes de adicioná-lo à lista de cristais.

Abra-a com o botão `Busca de fases (K)` da barra de ferramentas da janela principal ou com `Ctrl+Shift+K`.

!!! note "Eixo horizontal"
    A busca usa os valores d; portanto, a fonte e o comprimento de onda (o ângulo de difração em EDX, o comprimento de voo em TOF etc.) devem estar configurados corretamente. Verifique-os em [Parâmetros do perfil](4-profile-parameter.md).

## Procedimento básico

1. Selecione um perfil na janela principal.
2. Pressione `Buscar`. Os picos são detectados automaticamente (círculos vermelhos) e os candidatos são listados. Na primeira vez, a preparação do banco de dados demora um pouco.
3. Selecione um candidato para exibir suas linhas no perfil.
4. Pressione `▸` à esquerda de um nome para abrir as entradas da fase (autores, temperaturas, pressões e composições diferentes). Selecione uma entrada para exibir as linhas com seus parâmetros de rede.
5. Pressione `Adicionar à lista de cristais` para adicionar o candidato selecionado à lista de cristais. A lista não muda até então.

## Picos para a busca

| Configuração | Descrição |
| --- | --- |
| `Automático` | Detecta os picos automaticamente, a partir dos mais intensos. O número depende de `Sensibilidade` (até 8, 14 e 24 com baixa, média e alta). |
| `Manual` | Pressione `Escolher no perfil` e escolha picos no perfil. Basta um único pico. |
| `Copiar os picos automáticos` | Copia os picos detectados automaticamente para a seleção manual, para editá-los antes da busca. |
| `Excluir os picos dos cristais marcados (N)` | Não usa os picos explicados pelos cristais marcados na lista de cristais ([Encontrar a próxima fase](#next)). Só aparece quando há um cristal com átomos marcado. |

Na seleção manual, use as seguintes operações. Pressione `Esc` para concluir.

| Operação | Função |
| --- | --- |
| `Ctrl`+clique ou clique duplo | Adicionar um pico (ajusta-se ao máximo próximo, exceto com `Alt` pressionada) |
| Clique | Selecionar um pico |
| `Ctrl`+clique direito | Excluir um pico |

Após a primeira busca, o resultado é atualizado automaticamente a cada pico escolhido.

## Elementos

`Elementos...` abre a tabela periódica. Escolha os elementos que devem estar presentes (azul) e os que não devem (vermelho) e pressione `OK`. Quando os elementos da amostra são conhecidos, indicá-los reduz muito os candidatos. Para permitir, por exemplo, apenas Si e O, coloque todos os elementos em vermelho e volte Si e O para amarelo.

## Opções

| Opção | Descrição |
| --- | --- |
| `Tolerância de d` | Um valor d observado coincide com um do banco de dados quando a diferença relativa está dentro desta tolerância. O padrão é 0,5 %. |
| `Escala da rede` | Para amostras com a rede contraída ou expandida (alta pressão, alta temperatura etc.), todos os valores d de um candidato são escalados na mesma proporção. Uma faixa maior aumenta também as coincidências casuais. |
| `Sensibilidade` | Uma sensibilidade maior detecta picos mais fracos. |
| `Comparar as linhas dos candidatos com o perfil` | Usa as intensidades, além das posições das linhas, para ordenar os candidatos (só para perfis em 2θ com raios X monocromáticos). Desative se as intensidades não forem confiáveis, p. ex. com textura forte. |
| `Buscar de novo a cada alteração` | Após a primeira busca, busca de novo automaticamente sempre que os picos, elementos etc. mudam. |
| `Buscar também no COD` | Busca no COD (cerca de 500 000 entradas) além do AMCSD. É baixado sem perguntar se faltar ou não for a versão mais recente, e carregado no primeiro uso após cada início; ambos demoram (`Parar` não interrompe o download). O COD contém muitos compostos (inclusive orgânicos) que explicam apenas parte dos picos e podem ficar no topo por acaso; por isso, especifique os elementos (p. ex. excluir C). O carregamento do COD leva cerca de um minuto e usa cerca de 3 GB de memória. |

## Tabela de resultados

| Coluna | Descrição |
| --- | --- |
| `Cristal` | As entradas com o mesmo nome e grupo espacial são agrupadas em uma fase. O número de entradas aparece entre parênteses. |
| `Coinc.` | Número de picos coincidentes / número de picos usados na busca. São comparados com as 16 linhas mais intensas do candidato na faixa medida. |
| `Concord.` | De 0 a 100. Parte das alturas dos picos usados que a fase explica, menos as linhas esperadas que faltam no perfil. As linhas encobertas por outros picos não são penalizadas. |
| `Desvio` | Raiz quadrática média das diferenças relativas de d dos picos coincidentes. |
| `Escala` | Escala aplicada à rede do candidato para ajustá-la à medida (quando `Escala da rede` é usada). |

As fases muito menos prováveis que as demais e as fases dos cristais marcados (enquanto seus picos estiverem excluídos) normalmente ficam ocultas. Use `Mostrar mais N` para exibi-las.

!!! warning "Significado da concordância"
    A concordância não é probabilidade nem fração de fase e não pode ser comparada entre perfis.

Ao selecionar um candidato, as marcas no perfil têm o seguinte significado. Quando os candidatos não foram comparados com o perfil (opção desativada, ou EDX, TOF, nêutrons, elétrons etc.), todas as linhas recebem um ◇ laranja, haja ou não um pico.

| Marca | Significado |
| --- | --- |
| ◇ laranja | Há um pico correspondente |
| ◇ cinza | Indefinido (encoberto por outros picos ou fraco) |
| × vermelho | Mais baixo que o esperado, ou sem pico |

## Encontrar a próxima fase {#next}

Em uma mistura, é possível excluir os picos das fases já encontradas e procurar a próxima fase com os picos restantes.

1. Pressione `Adicionar à lista de cristais` para um candidato. `Excluir os picos dos cristais marcados (N)` é ativado automaticamente (a menos que você já o tenha alterado), e as marcas dos picos explicados pela fase ficam vazadas.
2. São listados os candidatos para os picos restantes. Os picos excluídos são substituídos pelos seguintes em intensidade.
3. Adicione a fase encontrada e repita até não restarem picos sem explicação.

Os picos excluídos são os explicados pelos **cristais marcados** da lista de cristais. Uma substância conhecida desde o início, como um padrão de pressão, pode ser excluída marcando-a na lista. Desmarque um cristal para recuperar seus picos. Quanto melhor ajustados os parâmetros de rede, mais exata é a exclusão dos picos.

!!! tip "Quando a segunda fase ou as seguintes não são encontradas"
    Em amostras com muitas linhas sobrepostas (p. ex. rochas), a segunda fase e as seguintes podem não aparecer no topo. Tente indicar os elementos, escolher apenas os picos que não se sobrepõem ou aumentar `Sensibilidade`.

## Como os candidatos são ordenados

Com `Comparar as linhas dos candidatos com o perfil` ativado, os candidatos são ordenados pela seguinte pontuação.

$$ \text{pontuação} = \frac{K}{n} + 2A - 0.25\,\frac{\delta}{t} $$

\(n\) é o número de picos usados, \(K\) o número de picos coincidentes, \(A\) a concordância (0 a 1), \(\delta\) o desvio e \(t\) a tolerância. Para a concordância, as intensidades do candidato são multiplicadas por um fator comum \(s\), escolhido para maximizar o valor a seguir.

$$ A = \max_s \frac{\sum_p \min(H_p,\; s\,C_p) - 2\sum_j \max(0,\; 0.7\,s\,I_j - h_j - 3\sigma_j)}{\sum_p H_p} $$

\(H_p\) e \(C_p\) são as alturas observada e calculada dos picos usados. Enquanto os picos dos cristais marcados são excluídos, \(H_p\) é a altura restante após subtrair a contribuição desses cristais (\(h_j\) não muda). \(I_j\), \(h_j\) e \(\sigma_j\) são a altura calculada de uma linha do candidato, a altura observada em sua posição e o ruído. O segundo termo é a penalidade pelas linhas esperadas que faltam. Alturas observadas maiores, devidas a linhas de outras fases, não são penalizadas, de modo que o método serve para misturas.

Com a opção desativada, os candidatos são ordenados pelo número de picos coincidentes, pelo desvio e conforme as linhas coincidentes sejam ou não linhas intensas do candidato. Em EDX, TOF, nêutrons e elétrons, contam apenas o número de picos coincidentes e o desvio.

## Observações

- Só podem ser comparados perfis medidos em 2θ com raios X monocromáticos. Em EDX, TOF, nêutrons e elétrons, usam-se apenas as posições, comparadas com as 16 linhas mais intensas para raios X.
- O banco de dados contém apenas linhas com d > 0,8 Å. Picos com d menor não coincidem com nenhum candidato; não os inclua na seleção manual.
- Fases com a mesma estrutura e redes parecidas (soluções sólidas etc.) podem ser difíceis de distinguir. Considere também os parâmetros de rede e a composição.
- Fases que não estão no banco de dados não podem ser encontradas.
- Os candidatos são apenas propostas. Confirme-os, p. ex., refinando os parâmetros de rede ([Ajuste de picos de difração](6-fitting-diffraction-peaks.md)) ou com uma análise Rietveld.
