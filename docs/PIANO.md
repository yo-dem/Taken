# Il piano

Dal 27 dicembre 2026 a fine giugno 2028. Le durate e le date sono stime da correggere a ogni tappa, non promesse.

## Il gioco che vogliamo finire

- **6-8 ore di storia**, più i collezionabili nelle aree segrete.
- **Cinque ambientazioni**: vicolo, tetti, porto, nave, isola.
- **Tre finali**, secondo i collezionabili trovati (50, 75, 100%).
- Senza testo nel gioco: la storia la raccontano i quadri e quello che fa il gattino.
- PC: Windows, Linux (Steam Deck compreso) e Mac. Prezzo di almeno 5 euro; con questa durata, da valutare 10-15.
- L'uso di strumenti AI si dichiara apertamente.

Quando il tempo non basta si taglia la quantità, mai la cura. L'ordine dei tagli è in fondo.

## Le ambientazioni

| | Durata | A cosa serve | Pronta entro |
|---|---|---|---|
| Vicolo | 45 min | si impara a muoversi, spingere, strisciare; i primi quadri | marzo 2027 |
| Tetti | 1 h - 1 h 15 | salti e percorsi in alto; le prime aree segrete | giugno 2027 |
| Porto | 1 h 30 - 1 h 45 | enigmi di altro tipo, il cane da cui scappare | settembre 2027 |
| Nave | 2 h - 2 h 30 | il cuore del gioco: stanze collegate, i topi, il naufragio | gennaio 2028 |
| Isola | 1 h - 1 h 30 | pochi enigmi, il padrone, i finali | marzo 2028 |

"Pronta" vuol dire: si gioca dall'inizio alla fine, ha i suoi suoni, si salva, sta a 60 fotogrammi al secondo sul PC con
grafica integrata, e l'hanno finita almeno tre persone senza aiuto.

## Le tappe

### 1. Il vicolo completo (gennaio - marzo 2027)

Oggi, a stima, il vicolo dura 10-15 minuti: lo spazio in gran parte c'è, mancano gli enigmi.

- [ ] Suoni: atmosfera, passi (asfalto, legno, acqua), fusa, miagolii, oggetti, saracinesca.
- [ ] Salvataggio in ogni punto e caricamento.
- [ ] Menu iniziale: crea partita, carica, opzioni, esci. Solo disegni, niente scritte.
- [ ] Opzioni: volume, sensibilità, tasti, qualità grafica.
- [ ] Altri 3-4 enigmi. La grata chiusa dietro il quadro della nave è il punto da cui proseguire verso i tetti.
- [ ] Decidere i collezionabili: che oggetti sono, quanti per zona, che cosa raccontano.
- [ ] Dividere il codice del vicolo (vedi "Lavorare in tre").
- [ ] Esportare una prima versione per Windows e una per Linux.
- [ ] Prova con almeno 5 persone che non conoscono il gioco.

### 2. I tetti (aprile - giugno 2027)

- [ ] La zona completa, con le prime aree segrete e i collezionabili.
- [ ] La personalizzazione del gattino a inizio partita.
- [ ] La misura del ritmo (sotto).

### 3. Il porto (luglio - settembre 2027)

- [ ] La zona completa, all'alba, con enigmi di altro tipo.
- [ ] Il cane: vede, insegue, si perde. Si scappa, non si combatte.
- [ ] Pagina Steam aperta, con immagini e un video.

### 4. La nave (ottobre 2027 - gennaio 2028)

- [ ] Le stanze, i topi, il naufragio.
- [ ] Demo pronta: il vicolo, e forse l'inizio dei tetti.

### 5. L'isola e i finali (febbraio - marzo 2028)

- [ ] La grotta, il padrone, i tre finali.
- [ ] Il gioco si gioca tutto, dall'inizio alla fine.

### 6. L'uscita (aprile - giugno 2028)

- [ ] Niente di nuovo: solo prove, correzioni, fluidità.
- [ ] Versione Mac, se c'è un Mac su cui provarla.
- [ ] Demo a uno Steam Next Fest prima dell'uscita: controllare per tempo date e regole.

## Il controllo di metà strada

Per ogni zona si segnano due numeri: le **ore di lavoro** di tutti e i **minuti di gioco** di chi la prova la prima volta.

Con tre persone a 10 ore a settimana, per 60 settimane, ci sono circa 1800 ore. Per 7 ore di gioco fanno poco più di
**4 ore di lavoro per ogni minuto giocato**, tutto compreso. Da soli, con 600 ore, sarebbero circa una e mezza.

A fine giugno 2027, con i tetti finiti:

- fino a 4 ore al minuto: si va avanti così;
- da 4 a 6: si accorciano porto e nave;
- oltre 6: quattro ambientazioni invece di cinque.

| Zona | Ore di lavoro | Minuti di gioco | Ore per minuto |
|---|---|---|---|
| Vicolo | | | |
| Tetti | | | |

## Le prove con altre persone

Si guarda chi gioca senza aiutare e senza parlare. Si segna:

- quanto dura, e dove smette;
- dove resta bloccato per più di due minuti;
- che cosa ha capito della storia;
- se chiede come continua: è il segnale che conta di più.

Le tre persone che hanno già provato il vicolo si sono dette interessate all'acquisto. Ora servono anche giocatori che non ci conoscono.

## Lavorare in tre

I due ingegneri potrebbero arrivare da gennaio 2027. Fino ad allora l'ordine delle tappe resta lo stesso, con meno cose in parallelo.

| Ruolo | Di cosa si occupa |
|---|---|
| A - direzione artistica | aspetto, animazioni, livelli, storia; approva tutto quello che si vede |
| B - sistemi | salvataggi, menu, opzioni, suoni, versioni per i tre sistemi, fluidità |
| C - gioco | enigmi, nemici, collezionabili, prove automatiche |

- **Prima di cominciare**: per iscritto le quote, di chi sono codice e gioco, e cosa succede se uno lascia.
- **Codice**: `Alley` è un'unica classe divisa in molti file. Prima che ci lavorino in tre va divisa: ogni luogo la sua
  classe, e gli oggetti riusabili (cose da spingere, cuscini, ciotole, quadri, gomitoli) fuori dal vicolo.
- **Rami**: ognuno sul suo, piccoli, uniti a `main` almeno ogni settimana con una pull request letta da un altro.
- **`CLAUDE.md`** vale per i Claude di tutti e tre: chi cambia una regola la scrive lì, nello stesso commit.
- **Una volta a settimana** si gioca insieme l'ultima versione, e si decide che cosa togliere.

## Decisioni ancora aperte

- Cosa vede chi finisce con meno del 50% dei collezionabili. Proposta: il padrone si ritrova sempre, i collezionabili
  cambiano il significato del finale.
- La zattera tra nave e isola: per ora non è prevista.
- Chi fa suoni e musica: librerie con licenza adatta, o una persona pagata.
- Salvare mentre si è inseguiti: si può, o solo al sicuro?
- Il prezzo.

## Se il tempo non basta, si taglia in quest'ordine

1. La versione Mac all'uscita.
2. Parte della personalizzazione del gattino.
3. Stanze della nave.
4. Una parte del porto.
5. Il terzo finale.

Non si tagliano: suoni, salvataggi, prove con altre persone, e i tre mesi finali.
