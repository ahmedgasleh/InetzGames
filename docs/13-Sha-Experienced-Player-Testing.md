# Tijaabada Sha ee ciyaartoyda khibradda leh

## La ciyaar kombiyuutarka / Computer play

Heer kasta tijaabi. Midabka beddel. Yaa bilaabay? Goorma ayuu kombiyuutarku
sameeyay dhaqaaq aadan filayn? Record level, seat, starter, position and
expected reply. Distinguish weak strategy from an illegal move. Compare
[requests and captures](20-Sha-Offline-Computer-Gameplay.md) from both sides.

## Sida loo tijaabiyo

Laba qof ha ku wada ciyaaraan hal qalab. Ka dooro **Dejinta → Soomaali**,
ku noqo bogga hore, dabadeed dooro **Ciyaar Sha**. Doorta qofka bilaabaya
oo taabta **Bilow ciyaarta**. Dhammeeya ugu yaraan laba ciyaarood.
Marka hore sida aad caadi ahaan u ciyaartaan u ciyaara. Ka hor intaadan
akhrin waxa barnaamijku samaynayo, sheega waxa aad filaysaan iyo sababta.

- Midkiin kasta ha dhigo 12 xabbo, marba qof. Qora qofkii ugu horreeyay
  ee saddex safay, qofkii wax ka qaaday iyo qofkii dhaqaaqay marka xigtay.
- Taabo xabbadaada, dabadeed meel bannaan oo ku xiran. Tijaabi dhaqaaq
  aan bannaanayn. Marka aad saddex safato, isku day inaad xabbad ka qaaddo
  kuwa kaa soo horjeeda. Kala jebiya safka oo dib u dhisa.
- Isku daya inaad qofka kale ka xirtaan meelaha uu u dhaqaaqi karo.
  Marka ciyaartu dhammaato, hubiya cidda guulaysatay iyo sababta.
  Taabta **Ciyaar mar kale**. Ma qofkii guulaystay baa bilaabay?
  Sidaas ma u ciyaartaan?
- Ma caddahay qofka ay markiisa tahay? Haddii eray ama farriin idin
  wareeriso, qora sida ay u qoran tahay iyo sida aad u dhihi lahaydeen.
  Haddii wax aan caadi ahayn dhacaan, sawir ka qaada looxa ka hor inta
  aydnaan bilaabin ciyaar cusub.

## Session checklist for the facilitator

Use Settings → English and Play Sha for an English session. Record the build
and starter. Let players describe their usual rules independently before
comparing with these [prototype rules](06-Sha-Game-Rules.md). Try different
starters in separate fresh games. Use extra games for cases missed in play.

1. Check that each player recognizes their pieces, turn and counts on the
   smallest screen available. Note missed taps, clipped prompts or difficulty
   finding Settings, New game or Play again.
2. Alternate on empty dark squares. Try an occupied square. Check that no
   capture occurs before placement 24. Record each first formation.

| Placement result | Initial captures | First normal move |
| --- | --- | --- |
| Both qualify, try either order | First to form, then the other | First to form |
| Only one qualifies | That player once | Opponent |
| Neither qualifies | Second to place once | First to place |

3. Check the one-capture limit per qualifying player even with several lines.
   Break the other player's line with the first capture and check that their
   earned capture remains available.
4. Move one direct connection to an empty square. Try a diagonal, a jump,
   an occupied destination and crossing D4. Check that rejected moves leave
   the turn intact. Capture a piece in a line. Confirm the opponent moves next.
5. Try a recurring formation or “checkmate” strategy. With C5, E5, B6 and F6
   held, move D5 to empty D6, capture, let the opponent reply, then return
   to D5 if possible. Check for a capture on each newly completed line.
   An unchanged line earns none. Try disrupting the pattern by capturing
   a supporting piece. Ask when players consider the game decided.
6. Check a loss below three pieces and a loss with exactly three blocked.
   With three and a legal move, keep playing under normal movement limits.
   Record the final counts, winner and reason. Tap Play again after each
   color wins. Check the winner starts with an empty board and 12 pieces
   each. Ask whether that matches local practice.

## Seed 31 — Maxaa dhacaya haddii ciyaaryahan haysta 11 xabbo uusan dhaqaaqi karin?

Choose PlayerTwo first. Read each row left to right, alternating players
continuously. Columns A–G run left to right and rows 1–7 top to bottom.
See the [board map](07-Sha-Board-Definition.md#board-dimensions-and-coordinates)
and [original replay](09-Sha-Engine-Integration.md#reproduced-unresolved-blocked-state).

~~~text
D7 A7 A4 B2 F2 C5 B6 G7
E5 F4 D1 E4 F6 B4 C4 C3
D6 G1 E3 D2 D5 D3 A1 G4
~~~

PlayerTwo removes G4, then PlayerOne removes C4. Both have 11 pieces.
Ask what PlayerTwo should do now and record the answer before restarting.
Try [Request a Move and Concede](19-Sha-Jare-Oodan-Mobile-Integration.md).
Marka aad is dhiibto, ma caadi baa inaad ururiso xabbadahaaga haray?
Can you tell which pieces were collected on surrender and which were
captured earlier? Check both colors and suggest clearer Somali wording.
Ask whether the helper, capture choices and right to ask again are clear.
Codso dhaqaaq. Haddii aad weli xanniban tahay, maxaad samayn lahayd?
Try cancelling Is dhiib before confirming. Record the actual
screen in the [runtime checklist](12-Sha-Offline-Prototype-Verification.md).
After hearing each account, compare with [digital Option A](17-Sha-Jare-Oodan-and-Concession.md).

Xeerka barnaamijka la ansixiyey wuxuu oggol yahay in qofka xanniban uu
codsado in loo furo ama uu is dhiibo. Codsiga lama diidi karo. Haddii uu
weli xanniban yahay oo uu haysto in ka badan saddex xabbo, mar kale ayuu
codsan karaa. Sidee ayay tani ula mid tahay ama uga duwan tahay ciyaartiinna?

## Su'aalaha xeerarka dhaqanka / Open questions

Record examples and differing answers. Record traditional variations separately from approved digital behavior.

1. Haddii qof haysta in ka badan saddex xabbo uu dhaqaaqi waayo, maxaa la sameeyaa?
2. Goorma ayay ciyaartu barbaro ku dhammaataa? Yaa go'aamiya?
3. Haddii isla qaabkii looxu soo noqdo, imisa jeer ayaa la oggol yahay?
   Ma muhiim baa qofka ay markiisa tahay?
4. Haddii muddo dheer aan xabbad la kala qaadin, ma jirtaa xad? Sidee loo tiriyaa?
5. Sidee loo doortaa qofka bilaabaya ciyaarta koowaad?
6. Haddii labada qof ay saddex safeen ama midkoodna uusan safin, yaa marka
   hore wax qaada? Haddii safkaaga la jebiyo ka hor markaaga, weli ma qaadan kartaa?
7. Haddii hal dhaqaaq laba saf dhammaystiro, imisa xabbo ayaa la qaadaa?
   Haddii aanay jirin xabbad la qaadi karo, maxaa dhacaya?
8. Haddii qof is dhiibo ama ciyaarta ka tago, yaa guulaysta? Yaa bilaaba tan xigta?
9. Xeerar kale ama xaalado gaar ah ma jiraan? Tusaale ma ku muujin kartaa looxa?

## Jare Oodan iyo suugaanta / Follow-up interviews

Show the [owner's position](15-Sha-Blocked-Game-Analysis.md#owner-replay)
before suggesting a resolution. Record local variations and exceptions.

- Marka ciyaartu bilaabato, geesahee ayaad ku tartantaan? Maxaa dhaca
  haddii xabbadahaagu dhinac keliya isugu yimaadaan?
- Marka jare oodan dhaco, yaa codsada in loo furo? Qofka kale ma diidi
  karaa? Haddii hal dhaqaaq ku filnaan waayo, sidee loo sii wadaa?
- Haddii qofka furayaa saddex safo, xabbad ma qaadan karaa? Yaa ku xiga?
  Haddii saddex xabbo oo keliya kuu hareen, xeerku ma is beddelaa?
- Marka la dhammeeyo dhigista, sidee la isugu raacaa in qof is dhiibo?
- Goorma ayaa gabay la isu mariyaa? Sidee looga jawaabaa? Deegaannadu
  ma ku kala duwan yihiin? Ha duubin cod adigoon oggolaansho helin.

Refer authentic examples to the owner for [separate review](16-Sha-Traditional-Poetry-and-Cultural-Features.md).
Phase 06 remains pending.

## Warbixinta tijaabada / Feedback

Hal arrin ku qor foomkiiba. Magac iyo xog xiriir looma baahna. Sawirka
ka jar wax kasta oo gaar ah. Give the facilitator one copy per issue.
Use coordinates or a cropped screenshot and include the last few turns.

~~~text
Qalabka iyo nidaamka / Device and OS version:
Nooca barnaamijka / Build:
Luqadda / Language:
Khibradda Sha / Approximate years or frequency of play:
Xeer, eray ama dhib isticmaal / Rule, wording or usability issue:
Waxaad filaysay / Expected:
Waxa dhacay / Actual:
Looxa ama sawir / Positions by color or screenshot:
Qofkii bilaabay iyo tallaabooyinka / Starter and steps to reproduce:
Qofka ay markiisa tahay / Current turn and phase:
Sixitaanka aad soo jeedinayso / Suggested correction:
~~~
