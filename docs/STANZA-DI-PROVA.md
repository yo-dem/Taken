# La stanza di prova

La scena `scenes/test_room.tscn` (aprila e premi **F6**; con **F5** parte il gioco, cioè il vicolo) è il gattino in una stanza
grigia di blocchi da 1 m. Il visualizzatore del gatto (pose, gesti, cursori) è sempre
`scenes/cat_viewer.tscn`: aprilo e premi **F6** (avvia la scena aperta).

## Comandi

| Tastiera e mouse | Gamepad | Cosa fa |
|---|---|---|
| WASD o frecce | levetta sinistra, tutta spinta | muove il gatto: corre (circa 0,9 m/s) |
| + Shift (tenuto premuto) | levetta spinta in parte, o + dorsale destro | trotta (circa 0,35 m/s) e si ferma sui bordi |
| Spazio | A | salta su un mezzo blocco davanti; senza, mentre corre, il salto in corsa; sul bordo, salta su un altro ripiano vicino (fino a 68 cm) o, se non c'è, giù |
| C | B | si accuccia: giù a terra subito, da fermo o in corsa, e se cammina striscia; di nuovo C, Spazio o E e si rialza |
| E, o un click davanti a un disegno | X | prende il disegno che si guarda da vicino; vicino a un altro gatto, effusioni: una testatina, poi l'altro si siede e si strofinano le teste, tra i cuoricini (se il gatto ha ancora paura, gli chiude piano gli occhi, e quello si fida prima); accovacciato (C) vicino a un altro gatto, agguato: dimena il sederino, balza, si azzuffano per gioco e scappano ognuno per conto suo; se no beve, se è vicino a una ciotola di latte; si acciambella, se è vicino a un cuscino; dà colpetti con una zampa a una piantina vicina, se no all'aria; tenuto premuto, continua |
| TAB o I | Y | apre e chiude i disegni trovati (il gioco si ferma); A e D, le frecce o la rotella li fanno scorrere, Esc chiude |
| clic, poi mouse | levetta destra | gira la visuale attorno al gatto |
| Esc | | lascia il mouse |
| rotella | | visuale più vicina o più lontana |
| tasto destro del mouse (tenuto premuto) | grilletto sinistro | guarda ingrandito (2 volte); intanto la rotella ingrandisce ancora, fino a 8 volte; lasciato, tutto torna come prima e la volta dopo riparte da 2 |

All'avvio il gatto è seduto, e la telecamera arriva da lontano e dall'alto e si avvicina rallentando fino al gatto (circa 4 s, a 1,2 m da lui); la rotella la interrompe subito, e intanto puoi già girarla col mouse.

Con **C** (B sul gamepad) si accuccia dove si trova, anche se era seduto; con una direzione striscia, lasciato lì guarda in giro restando basso. Di nuovo C e si rialza. A sedersi ci pensa da solo, durante l'attesa. In salto o durante una giravolta C non fa nulla. `drive=sit` prova il tasto.

Le direzioni sono quelle della telecamera: avanti è "via da me".

## Come è fatta (per leggere il codice)

- `scripts/Game/TestRoom.cs`: costruisce la stanza dal codice. Ogni blocco è uno `StaticBody3D` con
  un `MeshInstance3D` (la forma che si vede) e una `CollisionShape3D` (quella che urta). La lista
  `Blocks` dice dove stanno blocchi e colonne, `HalfBlocks` i mezzi blocchi (alti 50 cm, a terra o
  sopra un blocco) che fanno da gradini: si possono cambiare per provare altre stanze.
- `scripts/Game/CatController.cs`: il gatto come `CharacterBody3D`. I comandi scelgono direzione e
  andatura; il corpo avanza **esattamente** alla velocità con cui le zampe spingono il pavimento,
  così una zampa appoggiata non scivola. `MoveAndSlide()` fa il resto (muri, pavimento).
- `scripts/Game/FollowCamera.cs`: un perno che segue il gatto, con uno `SpringArm3D` che accorcia la
  distanza quando dietro c'è un muro, così la telecamera non lo attraversa.
- `scripts/Game/Controls.cs`: le azioni di input (tasti e gamepad), create dal codice. Si potrebbero
  fare anche in *Progetto > Impostazioni progetto > Mappa input*.

## Cosa manca ancora

- **Curve strette**: in curva le zampe appoggiate restano al loro posto finché possono (fino a 1 cm),
  poi ruotano un poco su se stesse; petto, collo e testa si piegano dentro la curva
  (`scripts/Cat/PaperCat.Turn.cs`). Nelle curve molto strette al passo le gambe si allungano appena.
- **Arrampicarsi**: niente appigli. Il gatto salta al massimo mezzo blocco: un blocco intero si sale a
  gradini (un mezzo blocco, poi il blocco). Se servirà, l'arrampicata verrà come gesto a parte, dove
  il livello offre a cosa aggrapparsi (una tenda, una corda, un muro rovinato).

## Dove guarda

Il gatto gira la testa dove guarda la visuale (il collo segue la testa un attimo dopo), e alza o
abbassa il muso con lei. Mentre si muove guarda invece dove sta andando, e così la testa anticipa
le curve. Il corpo si gira solo quando lo muovi tu: da fermo, girare la visuale muove solo la
testa. Le svolte prendono e perdono velocità gradualmente, senza partire e
fermarsi di colpo. Il codice è in `scripts/Cat/PaperCat.Look.cs` (la testa) e in
`scripts/Game/CatController.cs` (la svolta del corpo).

Il giocatore corre di norma e trotta con Shift; la camminata resta al gatto, per fermarsi e girarsi. Accelerando il gatto parte subito nell'andatura chiesta (da
fermo alla corsa in poco più di mezzo secondo, per scappare); rallentando passa per le andature in
mezzo, e frenando dalla corsa fino a fermarsi fa qualche passo di camminata.

## Quando lo lasci stare

Se non tocchi i comandi, il gatto racconta da sé una piccola storia, ogni volta diversa e sempre più
tranquilla (`scripts/Game/CatIdle.cs`). Dura circa uno o due minuti:

1. **Vigile, in piedi:** (salta questa parte se è già seduto, come all'avvio) respira, si guarda intorno, a volte scuote la testa, a volte si stiracchia,
   in ordine qualsiasi.
2. **Si sistema:** si siede, a volte si guarda intorno.
3. **Si lava:** si lecca una zampa e se la passa sulla testa; a volte rifà lo stesso con l'altra.
4. **Si riposa:** resta seduto, a volte si guarda intorno un'ultima volta.
5. **Si addormenta:** si acciambella direttamente da seduto, oppure prima si alza e si stiracchia;
   poi dorme (occhi chiusi, respiro lento) finché non lo muovi.

Ogni gesto viene una volta; al massimo due gesti tornano una seconda volta, poi la storia va avanti
(leccata e passata sulla testa contano come un gesto solo). Tra un gesto e l'altro ci sono pause di
qualche secondo. Per vedere la storia scritta nella console:
`drive=1 idlelog=1` (aggiungi `idleseed=<numero>` per un'altra storia).

Appena lo muovi, lascia quello che sta facendo e parte. Nel visualizzatore: **9** si scrolla,
**0** si lava, **Z** dorme, **X** striscia; la sezione «Acciambellato» del pannello regola la posa da addormentato.

## Salire e scendere dai blocchi

Il codice è in `scripts/Cat/PaperCat.Jump.cs` (il movimento del corpo e delle zampe) e in
`scripts/Game/CatController.cs` (`TryUp`, `TryDown`, `Carry`: cercare il blocco, guidare il corpo).

- **Lasciando i comandi:** il gatto prosegue rallentando per circa un secondo e mezzo prima di fermarsi
  (cursore «Lasciando i comandi: frena in», nella sezione della corsa). Davanti a un bordo o a un muro invece
  si ferma in tempo.
- **Partenza:** se il gatto è seduto o sta facendo un gesto, premendo una direzione prima si rimette in
  piedi (0,3 s) e poi parte camminando con le zampe, senza scivolare.
- **Dietro front:** chiedendo una direzione a più di 120° da quella in cui va (per esempio S mentre corre
  avanti) il gatto non fa il giro largo ma si gira quasi sul posto, su un piccolo arco a U (circa 7 cm): le zampe davanti restano lì e zampettano, il
  sedere gira attorno a piccoli passi fitti. Niente gira tutto insieme: prima la testa, poi il petto, per ultimo il
  sedere, col corpo che si piega a C tra loro e la coda che spazza come un timone. Se va
  veloce prima frena fin quasi a fermarsi (circa 0,6 s, sempre a passi; cursore «Di corsa: frena prima di
  girarsi»), poi gira; se tieni premuto riparte già sulla fine del giro, senza pausa
  (`scripts/Cat/PaperCat.About.cs`).
- **Davanti a un muro o a un blocco:** se ci vai contro senza Spazio, il gatto rallenta in tempo e si
  ferma a circa 22 cm (dove staccherebbe il salto), senza sbatterci; da lì Spazio fa il salto.
- **Su:** vai verso un blocco e premi **Spazio**. Se la faccia del blocco è entro 1 m davanti, più o
  meno di fronte, alta al massimo mezzo blocco (50 cm) e sopra c'è spazio, il gatto si mette dritto davanti al
  blocco e salta. Da fermo salta solo da vicino (circa 22 cm dal muro, cursore «Stacco da fermo»):
  se è più lontano prima ci va trotterellando, e si ferma se lo giri da un'altra parte; arrivando di
  corsa stacca più lontano, perché la velocità lo porta avanti mentre si raccoglie.
  Il salto: si raccoglie e spinge con le zampe dietro (le davanti si staccano per prime) e arriva a
  pelo: l'arco (vero, con la gravità) lo porta solo fin dove le zampe davanti arrivano sul bordo, col
  corpo contro la parete e il muso in su. Lì resta appeso un attimo; poi un piccolo salto: le due
  zampe dietro spingono insieme contro la parete mentre quelle davanti tirano, e nello sforzo la testa
  si abbassa verso il petto guardando avanti; il corpo sale oltre il bordo e si
  raddrizza, le zampe davanti fanno un passo avanti e quelle dietro salgono sopra
  (`scripts/Cat/PaperCat.Hang.cs`; cursori «Arriva a pelo», «Appeso al bordo», «Si tira su»).
  Se arrivava di corsa, la velocità si spegne mentre si raccoglie. Davanti a un blocco intero Spazio non fa nulla: è troppo alto.
- **Da un ripiano all'altro:** vicino a un bordo, da fermo o in movimento, **Spazio** salta sul ripiano di fronte se il vuoto è al massimo 68 cm (poco più di tre volte il gatto), al massimo 25 cm più in alto o 36 più in basso. Il gatto si gira se serve, arretra acquattato, prende la rincorsa e si slancia, atterrando ben dentro; se non tieni premuta una direzione, l'abbrivio lo porta avanti ancora qualche passo (circa 20 cm, meno se il bordo è vicino).
- **Giù:** correndo verso un bordo il gatto non si ferma: scende nella sua falcata, senza bisogno di Spazio. Si ferma sul bordo solo se trotta (**Shift**; da lì **Spazio** scende), se lasci i comandi o se sotto non può scendere (troppo alto, o cose su cui non sale). Quanto è svelta la discesa: cursore «Scende: quanto è svelto». Scende come un gatto vero: si sporge col muso in giù e
  mette le zampe davanti sulla parete, una dopo l'altra, mentre quelle dietro reggono il peso sul
  blocco; resta un attimo in equilibrio, poi le zampe dietro lo spingono via; cade col corpo ripido, muso
  in giù, e atterra sulle zampe davanti; solo dopo la parte dietro scende e si riassetta (`scripts/Cat/PaperCat.Descend.cs`; cursori «Scende»). Fino a
  2,2 m.
- **Mai con le zampe nel vuoto:** prima di ogni passo, svolta o giravolta il gioco controlla che sotto
  tutte e quattro le zampe ci sia pavimento; se no, quel movimento non lo fa. Solo la testa può
  sporgere oltre il bordo, quando guarda giù. La giravolta di solito fa perno sulle zampe davanti;
  sul bordo sceglie da sola un perno che la tenga sul blocco (il centro del corpo o le zampe
  dietro), e se nessuno va bene si gira sul posto a passi. Vicino al bordo, nell'attesa, non si
  stiracchia e non si acciambella (resta seduto). Se mentre corre gli chiedi di tornare indietro
  proprio sul bordo, si gira subito, senza la frenata lunga.
- **Giù di corsa:** non perde velocità: passa il bordo nella sua
  falcata, senza restare in equilibrio, col muso in giù, si lancia con la velocità che
  aveva, e appena le zampe toccano terra riparte di corsa, dalla velocità con cui è atterrato. Anche
  dopo la discesa da fermo, se tieni premuta una direzione, riparte di corsa appena atterrato.
- **Spingere:** contro una cosa che si può spingere il gatto si ferma, si alza sulle zampe dietro, ci appoggia le due davanti, che restano ferme lì, e spinge camminando con quelle dietro; una cosa con le ruote, quando smette, va avanti ancora un po' per abbrivio; smettendo torna a quattro zampe con un passetto indietro (`scripts/Cat/PaperCat.Push.cs`).
- Durante il salto i comandi aspettano: il corpo segue il salto dall'inizio all'atterraggio. Se
  salendo tieni premuta una direzione, si tira su in un solo slancio, più rapido, senza restare
  appeso, e appena le zampe dietro arrivano sul bordo parte di corsa, a piena velocità in un attimo.

Nel visualizzatore il tasto **B** fa il salto sul posto: il gatto resta fermo e sono il blocco
(trasparente) e il pavimento a muoversi intorno a lui. La
sezione «Salto sui blocchi» del pannello lo regola. Per provarlo nella stanza senza mani:
`drive=jump jumplog=1` (su un mezzo blocco da fermo, da lì sul blocco, giù dal bordo opposto, poi
al trotto verso il blocco con Spazio premuto: troppo alto, non salta). `drive=jumprun`: di corsa verso il mezzo
blocco con Spazio premuto, su entrambi, giù dal lato opposto nella falcata e via di corsa.
