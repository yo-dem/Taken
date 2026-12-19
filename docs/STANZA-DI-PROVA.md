# La stanza di prova

Premendo **F5** in Godot parte la scena principale, `scenes/test_room.tscn`: il gattino in una stanza
grigia di blocchi da 1 m. Il visualizzatore del gatto (pose, gesti, cursori) è sempre
`scenes/cat_viewer.tscn`: aprilo e premi **F6** (avvia la scena aperta).

## Comandi

| Tastiera e mouse | Gamepad | Cosa fa |
|---|---|---|
| WASD o frecce | levetta sinistra, tutta spinta | muove il gatto: corre (circa 0,9 m/s) |
| tasto destro del mouse | | corre avanti, come W |
| + Shift | levetta spinta in parte, o dorsale destro | trotta |
| Spazio | A | salta su un blocco davanti; senza blocco, mentre corre, il salto in corsa; sul bordo, salta giù |
| clic, poi mouse | levetta destra | gira la visuale attorno al gatto |
| Esc | | lascia il mouse |
| rotella | | visuale più vicina o più lontana |

Le direzioni sono quelle della telecamera: avanti è "via da me".

## Come è fatta (per leggere il codice)

- `scripts/Game/TestRoom.cs`: costruisce la stanza dal codice. Ogni blocco è uno `StaticBody3D` con
  un `MeshInstance3D` (la forma che si vede) e una `CollisionShape3D` (quella che urta). La lista
  `Blocks` dice dove stanno blocchi e colonne: si può cambiare per provare altre stanze.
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
- **Arrampicarsi**: niente appigli né salti oltre 1 blocco: per salire più in alto servono appoggi intermedi.
- **Attesa**: da fermo il gatto respira e si guarda intorno, ma non fa ancora i gesti da solo.

## Dove guarda

Il gatto gira la testa dove guarda la visuale (il collo segue la testa un attimo dopo), e alza o
abbassa il muso con lei. Mentre si muove guarda invece dove sta andando, e così la testa anticipa
le curve. Il corpo si gira solo quando lo muovi tu: da fermo, girare la visuale muove solo la
testa. Le svolte prendono e perdono velocità gradualmente, senza partire e
fermarsi di colpo. Il codice è in `scripts/Cat/PaperCat.Look.cs` (la testa) e in
`scripts/Game/CatController.cs` (la svolta del corpo).

Il giocatore usa solo trotto e corsa. La camminata resta solo come passaggio: il gatto la fa da sé
partendo da fermo verso la corsa e frenando dalla corsa fino a fermarsi.

## Quando lo lasci stare

Se non tocchi i comandi, il gatto racconta da sé una piccola storia, ogni volta diversa e sempre più
tranquilla (`scripts/Game/CatIdle.cs`). Dura circa uno o due minuti:

1. **Vigile, in piedi:** respira, si guarda intorno, a volte scuote la testa, si guarda di nuovo
   intorno (mai tre volte di fila).
2. **Si sistema:** a volte si stiracchia, poi si siede.
3. **Si lava:** una o due volte (di rado tre), ogni volta da un lato: si lecca la zampa, se la passa
   sulla testa, a volte la rilecca; la volta dopo usa l'altra zampa. Tra una e l'altra si guarda
   intorno, si scrolla o resta seduto.
4. **Si riposa:** resta seduto e si guarda intorno un'ultima volta.
5. **Si addormenta:** si acciambella direttamente da seduto, oppure prima si alza e si stiracchia;
   poi dorme (occhi chiusi, respiro lento) finché non lo muovi.

Tra un gesto e l'altro ci sono pause di qualche secondo. Per vedere la storia scritta nella console:
`drive=1 idlelog=1` (aggiungi `idleseed=<numero>` per un'altra storia).

Appena lo muovi, lascia quello che sta facendo e parte. Nel visualizzatore: **9** si scrolla,
**0** si lava, **Z** dorme; la sezione «Acciambellato» del pannello regola la posa da addormentato.

## Salire e scendere dai blocchi

Il codice è in `scripts/Cat/PaperCat.Jump.cs` (il movimento del corpo e delle zampe) e in
`scripts/Game/CatController.cs` (`TryUp`, `TryDown`, `Carry`: cercare il blocco, guidare il corpo).

- **Su:** vai verso un blocco e premi **Spazio**. Se la faccia del blocco è entro 1 m davanti, più o
  meno di fronte, alta al massimo 1 blocco e sopra c'è spazio, il gatto si mette dritto davanti al
  blocco e salta. Da fermo salta solo da vicino (circa 22 cm dal muro, cursore «Stacco da fermo»):
  se è più lontano prima ci va trotterellando, e si ferma se lo giri da un'altra parte; arrivando di
  corsa stacca più lontano, perché la velocità lo porta avanti mentre si raccoglie. Il salto: si raccoglie e spinge con le zampe dietro (le davanti si staccano per prime). Su
  un blocco intero (oltre 60 cm) il salto è in due: un primo arco fino a circa metà parete, dove si
  raddrizza contro il muro con le quattro zampe raccolte; poi sale la parete con due spinte (ogni volta
  le zampe davanti si spostano più in alto, quelle dietro lo spingono su distendendosi e poi lo
  raggiungono; cursori «Sul muro: quanto sale / durata di ogni spinta»); infine le zampe davanti si
  staccano e si protendono verso l'alto, quelle dietro lo spingono via, e un ultimo arco lo porta
  oltre il bordo. Le zampe davanti atterrano sul bordo, quelle dietro subito dietro di loro, poi le
  davanti fanno un passo avanti. Su qualcosa di più basso basta un arco
  solo. Gli archi sono veri (la gravità); in volo le zampe davanti si allungano verso il bordo e
  quelle dietro si raccolgono; atterra sulle davanti, le dietro arrivano un attimo dopo, il corpo
  ammortizza. Se arrivava di corsa, la velocità si spegne mentre si raccoglie.
- **Giù:** arrivato al bordo si ferma e non cade. Per saltare giù premi **Spazio**, oppure continua a
  spingere verso il vuoto per quasi un secondo. Salta giù fino a 2,2 m.
- Durante il salto i comandi aspettano: il corpo segue il salto dall'inizio all'atterraggio.

Nel visualizzatore il tasto **B** fa il salto sul posto: il gatto resta fermo e sono il blocco
(trasparente) e il pavimento a muoversi intorno a lui. La
sezione «Salto sui blocchi» del pannello lo regola. Per provarlo nella stanza senza mani:
`drive=jump jumplog=1` (su da fermo, giù dal bordo, su al trotto, giù dal fianco).
