# K38 — Winter famines: the hungry froze together

Measured with `Tests/WorldReport` (game opening, realism preset, 128×128 map, two towns, built-in species values), seeds
1–20 × 240 days, this branch against main 66244f4, the same command for both. A die-off is a day on which a town's
population falls by at least 10, or by at least 8%.

## Before
- KNOWN_ISSUES K38 recorded 71–96 human exposure deaths over 240 days on seed 1. On main the 20 worlds have 330 exposure
  deaths (329 of them humans and demons) on 6 worlds, all after day 120 and on single days about 28 days apart.
- A year is 28 days (7-day seasons). Every die-off falls on winter days 4–7. There are 17 die-off town-days in 5 of 40
  towns (seed 1 Ashford; Cinderhold on seeds 15, 17, 18 and 19), and they hold 94–97% of all human and demon starvation
  and exposure deaths. The 15 worlds without a die-off have none.
- Seed 1: Ashford grows to about 130–139 people, its store runs empty and stays empty for about four days, and on day 138
  (snow) a third of the town dies: 30 by exposure and 13 by starvation, 139 → 96. The store refills the next day, dozens
  are born within a week, and the cycle repeats on days 168, 194 and 224.
- While the store is empty, Eat starts rise from about 300 to 6,000 a day (about 24 for each hungry member, one every
  100 ticks) and Work starts from 5,454 on day 133, the last day with food, to 6,923–8,804 a day on days 134–137. Work
  starts had already risen as the store ran down and members went out to gather: 1,057–1,504 a day on days 124–127,
  4,860–5,454 on days 130–133.

## Causes
1. **The hungry could not sleep or go indoors.** Sleep (`WantsToSleep`) and shelter when badly hurt (`NeedsShelter`) both
   needed hunger below 300,000. In a winter famine the hungry stayed outdoors all night. A sheltered sleeper gains health
   on a winter night; a hungry member awake all night loses 116,000 (clear) to 488,000 (snow), and above 500,000 hunger
   472,000 to 1,216,000. Everyone in a town shares the weather and the same exposure checks, so the starving group's
   health runs down together and crosses zero on the same day, usually a snow day. Cold is the only damage below maximum
   hunger, so most of these deaths are recorded as exposure.
2. **A futile loop.** The RD walk home for food never checked the store, and arriving home cleared the food-search
   cooldown, so a starving member walked between an empty store and a failed search about 24 times a day. T006 says
   there are no endless retries.
3. **Towns overshoot.** A conception needs only 2 food a member in store, about one day of eating, so every summer about
   30 are born that the winter cannot feed (6 fixed farm plots make about 30 food a day in winter). That is a balance
   question and is left to the owner.

## Fixes (Body on only; default options unchanged)
- No walk home for food while the town's store is empty, unless the member carries food that the walk takes home: then
  the load goes into the store and it eats there. Members know their own town's store, as in `PlanWork`. For a member
  that works first (below), the walk is nothing within a tile of the town centre, where its work delivers the load. A
  member that rests rather than works takes its load to the store from anywhere, the centre included (arriving there
  puts it in the store on the spot): its work would not deliver it. A parent with a hungry child of its own in reach
  does not set out with the food if its work would feed the child from its hands (R7) now or after a fatigue rest: a
  worn-out parent rests a while, then feeds the child. A badly hurt or feverish parent, whose rest is long, takes the
  food home child or not, and so does a father while the child's mother can run errands (R7 sends her, not him). More
  than a tile from the centre, feeding the child first is a change from main, where the walk home took the load to the
  store first and the child was fed from the store later (by day 20 ticks later; at night main went to bed first).
  Within a tile of the centre main had no walk home and fed the child first too (a worn-out parent after its rest). A
  parent already on its way home, or walking home for water, goes on to the store while its food-search cooldown runs,
  as on main (Still open). Trade cargo is not taken.
- Coming home clears the food-search cooldown only if the store holds food (water as before).
- A town member with nothing to eat that it would go and get may sleep in its sleep window, and goes indoors when badly
  hurt in the cold. "Nothing to eat" means all of these:
  - its last food search found nothing in reach (the cooldown still runs);
  - its town's store is empty;
  - it holds no food that the walk home takes to the store (above);
  - if work comes before rest for it (a worker, not a child or guard; not badly hurt, feverish or worn out), it holds no
    food that work delivers, and its town has no ripe crop that work would harvest from where it is: within the harvest
    search's 8 tiles, or anywhere once it is beyond the town grounds or on a trip, as work walks it home first. A plot by
    a danger it remembers does not count: the harvest search keeps clear of it.

  With food in the store, food it would fetch or a crop it would harvest, it eats, delivers or harvests first, as
  before. A badly hurt, feverish or worn-out member rests rather than work, so a ripe crop does not keep it out of bed
  or out of the cold. Food in its hands does, until the walk home has put it in the store (above), unless it is trade
  cargo or a worn-out parent holds it for its hungry child.
- Asleep, it gets up to search again when the cooldown ends, once its hunger outweighs the bed it is in (Sleep 280 plus
  the running action's 150: from hunger 430,000).
- Indoors out of the cold, hungry with nothing to eat and not yet recovered, it rests on to RecoveredHealth, as the fed
  do (FIX-R4). Each futile search gets it up; it lies down again instead of going back out at InjuredRestHealth.

Food in hand, ripe crops and the rest-on came from the first review; the work-before-rest rule, the reach and the child
from the second; the resting carrier, the trip and the remembered danger from the third; the worn-out parent from the
fourth (see Review below).

## Tests
Group K38 has 28 cases, with Body on unless stated:
- A hungry member 5 or 9 tiles out is not sent back to an empty store.
- Coming home to an empty store keeps the food-search cooldown; a stocked store still clears it.
- A hungry member with no food in reach sleeps at home and wakes to search about every 100 ticks. When the store is
  refilled while it sleeps, it gets up for it at once.
- The badly hurt and hungry go indoors in the cold and rest on, in long spells, to RecoveredHealth, as the fed do (the
  fed run first, as the measure).
- With food in store, the badly hurt and hungry eat there first, then go indoors.
- With wild food in reach, a hurt, hungry member eats first, as before.
- Saved and loaded worlds stay equal to the live one while hungry members sleep.
- Food in hand is food: a hungry worker at the centre (its work delivers) or 6 tiles out (the walk home) puts the load in
  the store before bed and eats, whether its search has just failed or not. Wood in hand is not food.
- A starving, badly hurt carrier on a mild day takes its food home and eats (it used to rest until it died holding it).
- Ripe crops are food: the hungry harvest them in the night and eat before bed. A hungry child and a hungry guard, who
  do not harvest, still sleep beside them.
- Resting on is for indoors in the cold: on a mild day the half-healed hungry get up, and in the cold they do not lie
  down outdoors.
- A hungry wild deer with nothing to eat roams in its sleep window: the rule is for town members.
- Default options (Body off): coming home leaves the food-search cooldown alone.
- Badly hurt and hungry in the cold with a ripe crop: indoors at once; healed past InjuredRestHealth it gets up and
  harvests. A copy saved and loaded indoors lives the same life, checked every 25 ticks.
- Feverish and hungry at night with a ripe crop: asleep at home.
- Badly hurt and hungry with food in hand, at the town centre or 6 tiles out in the cold, or starving at the centre on a
  mild day: it puts the food in the store and eats, never standing in its house with the food first; in the cold it then
  goes indoors.
- A ripe crop beyond the harvest search does not keep a hungry member 10 tiles out from bed; from home it harvests, eats
  and sleeps.
- Beyond the town grounds any ripe crop counts: work walks the member home and it harvests before it ever starts for bed.
- A hungry parent with food in hand feeds its hungry child first: by day before taking the food home, at night before bed.
  (Main took the food to the store first.)
- A worker with food in hand at the town centre delivers it before it starts for bed.
- A badly hurt (starving) or feverish hungry parent holding food, its hungry child in reach, takes the food to the store
  and eats.
- A worn-out hungry parent holding food, its search just failed and its hungry child in reach, rests and then feeds the
  child before any food goes to the store: a tile from the centre (fed at tick 3,156 at hunger 600,000 and 3,103 at
  800,000) and six tiles out (3,166 and 3,113), where main and 627871c put the food in the store at once.
- A member walking home from a trip, inside the grounds and more than 8 tiles from the only ripe plot, walks home and
  harvests before it ever starts for bed.
- A ripe crop by a danger the member remembers does not keep it from bed, and no work search fails; without the memory it
  harvests.
- Growing crops are not food: beside plots one short of ripe, a hungry worker goes to bed at home.
- Arriving at its bed worn out, with a ripe crop in reach, a hungry worker beds down; fresh, the bed-down replans to
  harvest. (The bed-down asks the sleep rule directly, without Think's ranking.)
- A badly hurt, hungry trader on its way home with unsold food sleeps where it stands, as a fed one does: a member on a
  trip is not walked home for needs. (An outbound trader's cargo cannot be set up in the one-town test village.)
- A thirsty member at the town centre with no water in reach makes 7 failed water searches in 300 ticks. The walk home
  for water is for members away from the centre: from the centre it would end where it starts, and arriving clears the
  water-search cooldown (100 searches in 300 ticks without that check).

Several cases start just after a failed food search (a test hook sets the 100-tick cooldown), the state in which the game
consults the rule: when an action ends within the cooldown. Without it the member's first search fails inside the same
decision, work starts, and the running action's bonus carries it past the rule.

Each rule was checked by breaking it on purpose, on the final code (5c173bf, with the final tests): 47 mutations, 46 of
which broke at least one K38 test. Those marked with a commit put back that version's rule. They are the 36 of the
627871c set that still apply as written, ten made for 5c173bf where its code changed (the parent rules, the fitness and
fatigue tests, the centre test) or is new (the worn-out parent, taken home or held for the child only at the centre; the
walk home for water), and 128a735's walk-home rule put back whole (the 627871c set's form of it no longer fits the code;
it breaks the same two tests as on 627871c). Six more of the new ones repeat rows below in 5c173bf's terms and broke the
same tests, except that the walk home taking any food in hand, which in that form also drops the trip test, broke the
returning trader's case too.

| Mutation | Fails |
|---|---|
| The walk home ignores the empty store | not sent back; sleeps at home; indoors; food in hand; ripe crops; hurt with a ripe crop; the parent; danger; unripe; worn parent |
| The empty store is known only when in sight | not sent back; worn parent |
| Coming home always clears the food cooldown | keeps the cooldown |
| Hunger blocks sleep again | sleeps at home; live equals loaded; food in hand; ripe crops; feverish; out of reach; danger; unripe; worn out; returning trader |
| Hunger blocks shelter again | indoors; hurt with a ripe crop |
| Hunger never wakes a sleeper | sleeps at home; ripe crops |
| The hungry sleep and shelter without a failed search | food in reach: eat first |
| The hungry sleep and shelter with food in store | stocked store first; worker at the centre |
| Food in hand is not food | food in hand; hurt carrier; the parent; worker at the centre |
| The walk home ignores food in hand | starving carrier; hurt carrier; resting parent |
| Nothing to eat ignores food the walk home takes | hurt carrier |
| The walk home takes any food in hand, the centre included | ripe crops; the parent; worn parent |
| The walk home ignores a hungry child | the parent; worn parent |
| A worker's walk home counts within a tile of the centre | ripe crops |
| The walk home is 128a735's: its own load, from beyond the centre, with no hungry child in reach (128a735) | hurt carrier; resting parent |
| No resting member takes its food home; a worker's walk is out at the centre and waits for a hungry child | starving carrier; hurt carrier; resting parent |
| A resting member is not sent home from the centre | hurt carrier |
| A resting parent keeps its food for the child | resting parent |
| A worn-out parent takes its food home, child or not (627871c) | worn parent |
| A worn-out parent keeps its food for the child only at the centre | worn parent |
| Nothing to eat ignores any food in hand (cfb8bbc) | returning trader |
| Food in hand counts only for the walk home | the parent; worker at the centre |
| Trade cargo counts for the walk home | returning trader |
| Wood in hand counts as food | food in hand |
| Ripe crops are not food | ripe crops; out of reach; beyond the grounds; trip; danger; worn out |
| Growing crops count as ripe | unripe |
| Any ripe crop counts, however far | out of reach |
| The 8-tile reach applies on a trip and beyond the grounds too | beyond the grounds; trip |
| On a trip only crops in reach count (128a735) | trip |
| A remembered danger does not matter (128a735) | danger |
| Any remembered danger rules out every plot | danger |
| Children count as workers | ripe crops |
| Guards count as workers | ripe crops |
| Food and crops count whatever the member's state | ripe crops; hurt with a ripe crop; feverish; hurt carrier; resting parent; worn out; returning trader |
| Health is not in the work-before-rest rule | hurt with a ripe crop; hurt carrier; resting parent; returning trader |
| Fever is not in it | feverish; resting parent |
| Fatigue is not in the work-before-rest rule | worn out |
| No rest on indoors | indoors |
| Rest on booked tick by tick | indoors |
| Rest on when it is warm too | rest on |
| Rest on outdoors in the cold too | rest on |
| Creatures without a town have nothing to eat | wild deer |
| The arrival block without its Body gate | Body off |
| Sleepers ignore a refilled store | sleeps at home |
| The walk home to a stocked store counts at the centre | ripe crops |
| The walk home for water counts at the centre | thirsty |
| Rest on for the fed too | none |

The one that breaks nothing, *rest on for the fed too*, is close to equivalent: a fed member's food search has failed
within the last 100 ticks only if something else fed it since, such as a parent feeding a child.

A change to `NeedsUrgent` (the sleeper's wake test) was tried and reverted: it made no difference, because the running
action is kept by its own rule.

Full suite: 296/296 (main 268 + 28). Game build 0 warnings; the 7 Godot acceptance scenes pass.

## Review
The first version (f4f5bbe) had an adversarial review: four reviewers (behaviour, interactions, tests, a skeptic of the
famine claim), and a separate refuter for each serious finding.
- **Food in hand was not food** (medium; three reviewers, confirmed). A hungry member carrying food (a harvest, gathered
  food, food for its child) with the store empty went to bed or indoors holding it. A starving, badly hurt carrier rested
  beside the empty store and died holding a meal: in a probe it died after 960 ticks, where main and this branch now put
  the food in the store after 12 ticks and eat after 14. In real worlds it was rare (seed 1: 11 sleep starts holding food,
  no deaths). Fixed: food in hand counts, and a carrier walks home to the store.
- **Ripe crops were not food** (low). On famine nights the hungry slept beside plots ready to harvest. Fixed.
- **The indoors test passed for the wrong reason** (medium, confirmed). The hungry left shelter at about 549,000 health,
  where the fed rest on to RecoveredHealth. On main the test's wait was met by a walk that crossed the house. Fixed: the
  hungry rest on indoors in the cold too, and the test needs a Rest at the house and compares with the fed.
- **Nothing limited the rule to town members** (medium, confirmed). A one-token change made hungry wild animals sleep and
  every test passed. Fixed with the wild-deer test.
- Two more test gaps (low) are closed: a refilled store must be eaten from within 30 ticks, and the Body-off arrival is
  pinned.
- **Members 9–10 tiles out no longer walk toward the centre while the store is empty** (low; refuted). In the 71 seed-1
  cases with food near the centre, it was a single unit, gone 1–13 ticks later, before such a walk could arrive (at least
  24 ticks), and no one was harmed. In the game, members gather for an empty store (the test village sets no food
  target), and a member whose search failed walks home as soon as the store holds food.
- The skeptic found the famine claim sound: on the worlds it checked (seeds 1, 17 and 19) the die-offs are gone, with no
  exposure or starvation deaths of townsfolk.

The fixes (cfb8bbc) had a second review, with probes; their numbers are from cfb8bbc:
- **Food in hand and ripe crops kept the unfit out in the cold** (high). Any ripe crop in town or any food in hand counted
  as food to fetch, but a badly hurt or feverish member rests (220) rather than work (150), so it fetched neither, and
  the food kept it from going indoors or to bed. A badly hurt member (health 300,000) 6 tiles from its house with one ripe
  plot rested outdoors 990 of 1,000 ticks; without the crop it went indoors at once. With the game's healing rate it died
  of exposure: after 1,300 ticks at −6 °C and 600 at −10 °C, where without the crop it healed indoors to 799,400. A
  feverish member slept 0 of 420 night ticks beside a ripe crop (373 without one). A badly hurt carrier holding 4 food at
  the town centre rested outdoors 594 of 600 ticks. Fixed: food in hand and ripe crops count only for a member that work
  would send before rest.
- **A ripe crop out of reach kept the hungry up** (medium). A member 10 tiles out at night, with the only ripe plot beyond
  the 8-tile harvest search, never slept: 7 failed path searches and 40 wanders in 410 ticks, health 700,000 → 590,000;
  without the crop it slept 365 ticks. Fixed: a crop counts within the harvest search's reach, or anywhere once the member
  is beyond the grounds.
- **The walk home beat feeding a child** (low). A hungry parent holding food put it in the store (tick 3,014) before it fed
  its hungry child (3,034); f4f5bbe fed the child at once (3,003). Fixed: the walk home waits while a hungry child of its
  own is in reach.
- While fixing these, the town's guard holding food at the centre was found wandering with it instead of going to bed:
  guards are given no work, so their food counts only for the walk home. (The game never puts food in a guard's hands; the
  third review moved those cases to a worker.) And the tests had to start just after a failed search for the rule to be
  consulted at all (see Tests).

The second fixes (128a735) had a third review, with probes: behaviour, tests, and a skeptic of the fixes. Their numbers
are from 128a735.
- **A parent that rests kept its food for a child it would not feed** (high; two reviewers). The walk home waited while a
  hungry child of its own was in reach, so that work could feed the child from its hands (R7). But a badly hurt,
  feverish or worn-out parent rests (220 or more) rather than work (150): it neither fed the child nor took the food to
  the store, and nothing-to-eat put it to bed or indoors with the food. A starving parent (health 400,000) 6 tiles out,
  its hungry child a tile away, rested 949 ticks and died at tick 3,960 holding all 4 food; a feverish one held it for
  the whole 1,200-tick probe (fever lasts up to 4,800). cfb8bbc and main put the food in the store at tick 3,014 and ate.
  Fixed: the child holds back the walk home only for a parent that works first; one that rests takes the food to the
  store, where the child can be fed from it.
- **A member walking home from a trip slept outdoors inside its own grounds** (low). More than 8 tiles from every ripe
  plot, a hungry returning trader whose search had failed found no crop in reach, though its work walks it home first;
  members on a trip sleep where they stand, so it slept 387 of 390 night ticks outdoors at −6 °C with six ripe plots at
  home. cfb8bbc and main walked home, harvested 25 and ate. Fixed: on a trip, as beyond the grounds, any ripe crop counts.
- **A ripe crop by a danger the member remembers kept it up all night** (low; so in cfb8bbc and main too). The harvest
  search keeps clear of plots within 2 tiles of a danger remembered in the last 600 ticks, but the crop still counted: a
  hungry worker at home started work 9 times, every search failed, and it slept 0 of 500 night ticks (447 without the
  memory). Fixed: such a plot does not count, as in the search.
- **A badly hurt carrier at the town centre died holding its food on a mild day** (low; so in cfb8bbc and main too). The
  walk home was nothing within a tile of the centre, and the injured rest (220) beat the delivery (150): a starving
  carrier rested 949 ticks and died at tick 3,960. In the cold, 128a735 went indoors first and walked the food back from
  its house. Fixed with the first finding: a member that rests rather than works takes its food to the store from
  anywhere; at the centre the arrival puts it in the store on the spot. A member that works first still delivers it there
  as work.
- **Tests** (tests reviewer). Two cases put food in the town guard's hands, which the game never allows (a member becomes
  a guard only with empty hands, guards are given no work, and the save check rejects a guard with cargo); one of them
  was the only case that pinned nothing-to-eat's walk-home clause. Both now use a worker, and the hurt carrier is also
  checked 6 tiles out in the cold, where without the clause it stood in its house with the food before putting it in the
  store (tick 3,026 instead of 3,017). No case pinned the ripeness test: with any growing plot counted, a hungry worker
  stayed up all night beside the fields. The case for crops beyond the grounds passed without its rule (from home, the
  bed-down replan harvested anyway); it now checks that the harvest comes before any start for bed. Two notes in this
  report were wrong: the fatigue clause decides whether a worn-out member beds down or rests when it arrives at its bed,
  because the bed-down asks the sleep rule directly, without Think's ranking; and the trip clause decides whether a badly
  hurt trader holding food cargo sleeps or rests awake, because nothing-to-eat uses it directly. New cases pin both.
- Not changed: a ripe crop in reach that the member cannot get to for another reason (terrain inside the search box, a
  running work cooldown) still keeps it up. The skeptic advised against gating the rule on the work cooldown, which would
  also send carriers to bed holding food (see Still open).

The third fixes (627871c) had a fourth review, with probes: behaviour, interactions and tests, and a refuter for each
finding. Interactions found nothing; the four findings were all confirmed, all low.
- **A worn-out parent took its hungry child's food to the store and ate it** (a regression against 128a735 only: main
  does the same once more than a tile from the centre). 627871c let every member that rests rather than works take its
  food home, child or not. But a worn-out parent's rest is short, and then its work feeds the child: 128a735 fed the
  child after a rest of about 150 ticks. With 627871c a hungry parent (from about 540,000, where the walk home outbids
  the fatigue rest) turned home and put the 4 food in the store, then ate 3 of it at hunger 600,000 (the child got the
  last one about 600 ticks later) or all 4 at 800,000 (the child went unfed). The refuter found it rare: at the game's
  rates a member reaches RestStartFatigue only after a sleepless night or many attacks (the highest fatigue in a
  three-day probe was about 356,000). Fixed in 5c173bf: the child holds back the walk home for every parent whose work
  would feed the child now or after a fatigue rest; only a badly hurt or feverish parent takes the food home child or
  not. A new case pins it.
- **Tests** (tests reviewer). The third fixes split the walk home's centre check into a thirst half and a food half, and
  only the food half was tested: with the thirst half removed every test passed, and a thirsty member at a town centre
  with no water in reach searched 100 times in 300 ticks instead of 7 (a town can be founded without water). A new case
  pins it. A test note and this report said the child-first order was as on main, but main took the food to the store
  first (the child was fed from the store 20 ticks later by day, not before bed at night); both now call it a change
  from main. The hurt trader's case set up a trader on its way home, whose food is not for sale: it is renamed and gives
  the real reason it sleeps. The Body-off note moved to its own case.
- This report said that the child of a parent who takes the food home eats from the store on its next search; in the
  review's probe the parent had eaten it all before the child searched. Corrected under Still open.


The fourth fixes (5c173bf) had a fifth review, with probes: behaviour, interactions and tests, and a refuter for each
finding but the last, checked here. Five findings, all low; one was refuted as already fixed.

- **A worn-out parent held back with its food can be hurt meanwhile and eat the food after all** (behaviour reviewer).
  Kept from the walk home by its hungry child, the parent rests hungry first, and in the cold or at maximum hunger it
  loses health meanwhile. If its health falls below InjuredRestHealth (500,000) before the rest ends, it takes the food
  to the store and eats it, some 100 to 400 ticks after 627871c's parent did. The refuter reproduced it and narrowed it:
  the parent's lowest health ran from 31,000 higher to 165,000 lower than with 627871c, lower the longer the rest (most
  from a fatigue of about 900,000, near two days awake, at −9 to −15 °C, or starving on a mild day) and, in the cold,
  higher when it is short (once fed it goes indoors, where 627871c's fed parent rested outdoors). Eating later and
  hungrier, it can eat all 4 where 627871c's parent ate 3 and left the child one. Nobody died, and the state (a worn-out
  parent with its own food, a hungry child in reach, a failed search, an empty store) never came up in the 20 worlds.
  Not fixed: under Still open, with two ways out.
- **A parent already on its way home, or walking home for water, eats the child's food** (interactions reviewer; the
  same on main and every fix while the food-search cooldown runs). The child holds back the walk home only as it is
  chosen. A parent that set out before its hungry child came into reach keeps walking (its 30-tick commitment, then the
  running action's bonus: the walk scores 300, and a food search, which scores hunger/1000 and wins ties, can overtake
  it only once the food-search cooldown has ended), and the walk for water is chosen on thirst alone: at the store the
  load goes in and the parent eats first, all 4 above hunger 750,000. This report and the code notes said that the
  parent feeds its child first; they now limit that to the walk as it is chosen. Not fixed: under Still open.
- **Tests** (tests reviewer). The worn-out parent's case put the parent a tile from the centre, where main has no walk
  home: a rule that held the food for the child only at the centre passed every test. The case now runs six tiles out
  too, where main and 627871c put the food in the store at once, and that rule fails it (a new row in the table). The
  mutation table was still 627871c's (refuted: rebuilt on 5c173bf by the time the refuter looked). The case's note and
  this report said that 627871c's parent ate all the food and left the child unfed; at hunger 600,000 it ate 3 and the
  child got the last one about 600 ticks later. Corrected.

## After
Realism preset, seeds 1–20 × 240 days, main 66244f4 → this branch (627871c). Day by day these worlds are the same as
those of 128a735 in every daily count but step time: the cases that 627871c changes do not come up in them.
The final code (5c173bf; 20013f3 changes only a test and comments) gives the same worlds again, day by day: the case it
changes does not come up in them either.

| Criterion | main | K38 | Needed | Met |
|---|---|---|---|---|
| 1. Work starts, seed 1, days 134–137 (empty stores) | 32,598 | 22,632 (0.69) | at most half | **no** |
| 3. Human and demon exposure deaths | 329 | 0 | at most 82 | yes |
| 3. Human and demon starvation plus exposure deaths | 460 | 0 | at most 230 | yes |
| 4. Die-off town-days | 17 | 0 | at most 8 | yes |
| 5. Worlds without deer / sheep / rabbits on day 240 | 6 / 2 / 5 | 5 / 2 / 7 | at most 8 / 4 / 7 | yes (rabbits at the limit) |
| 5. Starvation share of all deaths | 5.1% | 5.8% | at most 10.1% | yes |
| 5. Both towns lived in on day 240 | 20 worlds | 20 | at least 20 | yes |
| 5. People alive on day 240 | 5,202 | 5,234 | at least 4,682 | yes |
| 6. Golden hash, save schema | | unchanged | unchanged | yes |
| 7. Seed-1 sweep, save and load every 97 ticks over 160 days | | 3,958 round trips, no divergence | none | yes |
| 8. Mean step time, seeds 1–3, one run at a time | 0.3869 ms | 0.3722 ms (−3.8%) on 627871c; +2.3% on 5c173bf (below) | at most +10% | yes |

Step time on the final code (5c173bf), measured again at midday, alternating with main as before: 0.4214 ms against
main's 0.4120 ms, +2.3% (per seed −5.6%, −11.4%, +19.8%). The machine was in use by then (the owner at it, a session
restart and another agent starting work during seed 3's K38 run, whose 1.71 ms p99 against main's 1.31 shows it), so
this measurement is noisier than the night's on 627871c; both are within the bound. Against 627871c, 5c173bf changes
only TakesFoodHome, a few boolean tests made only for a member carrying food.

- **Criterion 1 is missed as written, though the loop is gone.** On this branch seed 1's Work starts stay flat through
  the empty-store days: 5,615–5,674 a day on days 134–137 (5,480–5,783 through day 140), against 4,746 on day 133, the
  last day with food. On main they rose from 5,454 to 8,804. Over days 134–137 the excess over four times day 133 fell
  from 10,782 to 3,648. The count covers both towns, which hold about as many members here as on main (252 against 256:
  Ashford 125 against 139, Cinderhold 127 against 117; both stores empty on days 134–137), so per member Work starts
  went from 21.3 a day on day 133 to 34.4 on day 136 on main, and from 18.8 to 22.5 here. The threshold was set from a
  wrong baseline: the handoff said Work rises "from about 1,000", but that was the level on days 124–127; by days
  130–133 gathering on a falling store already made 4,860–5,454 a day on main, so half of main's famine days (4,075 a
  day) lies below an ordinary pre-famine day. The tests show the rule directly (no walk back; the cooldown kept).
- Deaths by cause (humans and demons, 20 worlds): exposure 329 → 0, starvation 131 → 0, old age 987 → 1,025.
  The five die-off worlds: seed 1 94/36 → 0/0 (exposure/starvation), seed 15 32/21 → 0/0, seed 17 80/43 → 0/0,
  seed 18 36/1 → 0/0, seed 19 87/30 → 0/0.
- Stores still run empty in winter (1,124 → 1,114 town-days with an empty store at the end of the day); the town now lives
  through it. Seed 1: Ashford's store was empty on days 107–112, 134–140, 160–168, 190–196 and 218–224, and its
  population held through each (125 on days 134–140, 145 on days 160–168).
- No boom and bust: without die-offs there is no refill-and-birth surge after them. People born 6,249 → 5,859 (seed 1:
  384 → 271; seed 19: 478 → 365); people alive on day 240 are about the same (5,202 → 5,234; seed by seed −28 to +31).
- Behaviour, all 20 worlds: Sleep starts +14.1% (the hungry sleep in bouts and wake to search), Rest starts −35.4% and
  spells cast −39.1% (fewer hurt by the cold, fewer heals), Eat −15.5%, Work −10.5%, Mate −2.8%, taming −9.0%; flight
  about the same (+0.2%); trade 383 → 357 sales.
- **Side effect: herbivores starve more in winter.** Starvation deaths of sheep, deer and rabbits rose from 380 to 585
  (sheep 162 → 267, deer 126 → 175, rabbits 92 → 143), mostly in winter (all-species winter starvation 554 → 611). Hungry
  townsfolk now forage the winter plants around them instead of standing at the centre, and the 460 people who died in
  the winters on main live through them. Herbivores alive on day 240 fell from 4,739 to 4,533 (−4%). The species
  criteria hold, rabbits at the limit (7 worlds without rabbits on day 240, 7 allowed).

## Still open
- **Owner: towns still outgrow their winter food.** Conception needs only 2 food a member in store. Stores still run empty
  every winter; the town now survives it by foraging and sleeping, at the cost of the herbivores above. A winter-aware
  birth rule was not tried, because criteria 3 and 4 were met without it.
- **Owner: eating one's own dead.** Omnivores may eat any carcass, people included; on main the die-offs ended when the
  survivors ate the dead (299 meat units on seed 1's day 138). This branch has no die-offs, but the rule is unchanged.
- The hungry sleep in bouts: a sleeper with nothing to eat wakes when its 100-tick search cooldown ends, searches from
  where it lies, and goes back to sleep. This is the T006 retry spacing, not a loop, but it costs one path search per
  sleeper per 100 ticks.
- A member far from home with an empty store forages where it is; it learns that the store was refilled only on its next
  search within sight of the centre or the next walk home for another reason.
- **A member that went to bed hungry below 430,000 sleeps on when the store is refilled.** The running sleep scores 430
  (Sleep 280 plus the running action's 150) and Eat scores hunger/1000, so it gets up when its hunger reaches 430,000 or
  its sleep window ends. In a probe at 350,000 it ate 750 ticks after the refill; on main it stayed awake walking to the
  empty store and ate 10 ticks after. Waking it for a refilled store would also wake members who went to bed fed
  (FIX-R3 #9), so it needs its own rule and test.
- A badly hurt or feverish hungry trader holding food cargo sleeps where it stands at night, where it rested before;
  traders are not walked home for needs and do not go indoors (as on main). A healthy hungry trader stays up travelling,
  as on main, while it carries food cargo or any ripe plot waits at home: work counts them, though an outbound trader's
  work takes it to the buyer first.
- A ripe crop in reach that the member cannot get to for another reason (terrain inside the harvest search's 17×17 box,
  or its 60-tick work cooldown running) still keeps a hungry member up, with a failed path search every 60 ticks.
  Gating the rule on the work cooldown would also send carriers to bed holding food.
- A badly hurt or feverish parent takes its food to the store instead of feeding its child from its hands; the child
  gets only what is left in the store when it next searches, which in a famine may be nothing. A parent hurt in the
  middle of feeding turns home with the rest of the load.
- **A worn-out parent held back with its food for its child is hurt meanwhile in the cold or starving.** If its health
  falls below InjuredRestHealth (500,000) before its rest ends, it takes the food to the store and eats it after all:
  the child gets nothing from its hands, as with 627871c, and at times one unit less (the parent, hungrier by then, eats
  all 4). In the fifth review's probes the parent's lowest health ran from 31,000 higher to 165,000 lower than with
  627871c, lowest after the longest rests (from a fatigue of about 900,000, near two days awake). Nobody died; the state
  never came up in the 20 worlds. Two ways out, both new rules: take the food home at once when the rest would cost the
  parent too much (an estimate of the rest's length and of the damage meanwhile), or let a worn-out parent feed a child
  in reach before it rests (a change to the order of Rest and the feed errand).
- **A parent already on its way home with food, or walking home for water, does not stop for its hungry child while its
  food-search cooldown runs.** The child holds back the walk home only as it is chosen: at the store the load goes in
  and the parent eats first, all 4 above hunger 750,000. The same on main and every fix. In the fifth review's probe
  with wild food about, the child was fed from the parent's next load 44 ticks later. If the cooldown ends on the way, a
  parent whose hunger/1000 reaches the walk's 300 (for water, the thirst score plus 150) stops to search for food and,
  finding none, feeds the child; main and cfb8bbc go on to the store. This needs a walk that outlasts its 30-tick
  commitment, so from more than about 15 tiles out; one set out right after a failed search, from more than about 50
  (read from the code: the review's probes kept the cooldown running).
- A father holding food takes it to the empty store and eats there first while his hungry child's mother can run
  errands: R7 sends her, not him, so his work would not feed the child either. The same on main (read from the code, not
  probed).
