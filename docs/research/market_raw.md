# Market / competitor raw findings — "Rescue Works: Build, Drive & Recover"

All data below was retrieved on **2026-12-05** unless a failure reason is stated.
Source labels used throughout:
- **PRIMARY** = retrieved today directly from the official page (raw HTML via `curl`, or WebFetch of the same URL).
- **SECONDARY** = search-engine snippet, third-party article, or cached copy; not the official page.
- **NOT FOUND / NOT RETRIEVED** = could not be fetched or does not exist at the URL tried.

Method notes:
- Gameplay descriptions are "from store page / listing text" only. No game was played.
- CrazyGames listing pages are Next.js pages that embed a JSON payload (keys such as `games.items`, `topGames`, `topMobileGames`, `linkBoostedGames`) in the server-rendered HTML. The numbers below (`totalLikes`, `totalPlays`, `categoryName`, `releaseYear`, `gameThumbLabels`, `mobileFriendly`, `hasIap`, `isOriginal`) are copied verbatim from that payload. They are the same values the page renders.
- CrazyGames listing payloads carry **likes and play counts, but no star rating** (the `rating` field is absent / null on every record inspected). No rating values were visible on listing pages.
- Request geolocation reported by the page's own script: `countryCode: US`, city Ashburn, VA (i.e. a US data-centre view of the site).

---

## Task 1 — CrazyGames hot list and category/tag listings

### 1a. Hot list — https://www.crazygames.com/hot

- URL: https://www.crazygames.com/hot — HTTP 200, 195,516 bytes. Retrieved: 2026-12-05. PRIMARY.
- Page `<title>`: "Hot Games This Month on CrazyGames"
- Meta description: "Check Out the Best Games on CrazyGames According to Our Users: Try Them Now!"
- H1: "Hot Games". Sub-text rendered on the page (via WebFetch): "On fire right now." and "These games are blowing up in the last 24 hours — jump in before everyone else does."
- Payload: `games.pagination = {page:1, size:40}`, `games.total = 15`, 15 items. The whole hot list is 15 games.

| # | Title | URL | Category | Release year | Likes | Plays (lifetime) | Mobile-friendly | IAP | Thumb labels | Original |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | Chest Captain: Idle RPG | https://www.crazygames.com/game/chest-captain-idle-rpg | Clicker | 2026 | 603 | 92,492 | yes | no | hot-desktop, updated | no |
| 2 | Taco Tuesday! - Idle Tycoon | https://www.crazygames.com/game/taco-tuesday---idle-tycoon | Simulation | 2026 | 671 | 22,031 | no | no | hot-desktop, new | no |
| 3 | Button Bounty | https://www.crazygames.com/game/button-bounty | Clicker | 2026 | 227 | 11,099 | yes | no | hot-desktop, hot-mobile, new | no |
| 4 | Muscle Titans | https://www.crazygames.com/game/muscle-titans-mfn | Clicker | 2026 | 2,017 | 151,914 | yes | no | hot-desktop | no |
| 5 | Clean Slate | https://www.crazygames.com/game/clean-slate-pnn | Arcade | 2026 | 2,272 | 283,389 | yes | no | hot-desktop | no |
| 6 | Obby: +1 Digging Power per Click | https://www.crazygames.com/game/obby-1-digging-power-per-click | Arcade | 2026 | 11,136 | 505,623 | yes | yes | hot-desktop | no |
| 7 | Papaya Summer Farm | https://www.crazygames.com/game/papaya-summer-farm-sho | Simulation | 2025 | 5,922 | 1,188,821 | no | yes | hot-desktop | no |
| 8 | Blogger Dress Up | https://www.crazygames.com/game/blogger-dress-up | Beauty | 2026 | 5,704 | 288,475 | yes | no | hot-desktop | no |
| 9 | Mecha War: Colony Battle Royale | https://www.crazygames.com/game/mecha-war-colony-battle-royale | Action | 2026 | 4,980 | 345,991 | yes | no | hot-desktop, updated | no |
| 10 | Movie Star Dress Up | https://www.crazygames.com/game/movie-star-dress-up | Beauty | 2026 | 9,769 | 650,834 | yes | no | hot-desktop, hot-mobile | no |
| 11 | Merge Lagoon | https://www.crazygames.com/game/merge-lagoon | Puzzle | 2026 | 141 | 6,684 | yes | yes | hot-desktop, new | no |
| 12 | Dummy Smash Arena | https://www.crazygames.com/game/dummy-smash-arena | Action | 2026 | 350 | 14,369 | yes | no | hot-desktop, hot-mobile, new | no |
| 13 | Tank Clash 3D | https://www.crazygames.com/game/tank-clash-3d | Action | 2026 | 241 | 8,409 | no | no | hot-desktop, new | no |
| 14 | Rusty Roadtrip | https://www.crazygames.com/game/rusty-roadtrip | Adventure | 2026 | 522 | 7,422 | yes | no | hot-desktop, new, updated, originals | **yes** |
| 15 | Indian Bike Driving 3D | https://www.crazygames.com/game/indian-bike-driving-3d | Action | 2026 | 629 | 16,766 | yes | no | hot-desktop, new, originals | **yes** |

Observations on the hot list (facts only):
- Category mix of the 15: Clicker 3, Action 3, Simulation 2, Beauty 2, Arcade 2, Puzzle 1, Adventure 1.
- **No game in the hot list carries the "Driving" category.** The closest are "Indian Bike Driving 3D" (filed under Action) and "Rusty Roadtrip" (filed under Adventure). Both are CrazyGames Originals and both are 2026 releases.
- 13 of 15 are 2026 releases; one 2025 (Papaya Summer Farm).
- Play counts on the hot list range from 6,684 (Merge Lagoon) to 1,188,821 (Papaya Summer Farm). Likes range 141 to 11,136.
- Top-level categories offered in the site nav (verbatim): Action, Adventure, Arcade, Board, Card, Clicker, Driving, .io, Puzzle, Shooting, Simulation, Sports, Strategy, Trivia, Word. "Construction" and "Physics" are NOT top-level categories (Physics exists as a tag, see below).

### 1b. Which listing URLs resolve

| URL tried | Result | Final URL | Note |
|---|---|---|---|
| https://www.crazygames.com/t/driving | HTTP 200 (redirects) | https://www.crazygames.com/c/driving | Driving is a **category** (`/c/`), not a tag |
| https://www.crazygames.com/t/simulation | **HTTP 404** | — | Simulation is a category whose slug is `sim`, see `/c/sim` below |
| https://www.crazygames.com/c/simulation | **HTTP 404** | — | wrong slug; correct one is `/c/sim` |
| https://www.crazygames.com/c/sim | HTTP 200 | https://www.crazygames.com/c/sim | Simulation **category** |
| https://www.crazygames.com/t/physics | HTTP 200 | https://www.crazygames.com/t/physics | Tag |
| https://www.crazygames.com/t/truck | HTTP 200 | https://www.crazygames.com/t/truck | Tag |
| https://www.crazygames.com/t/construction | **HTTP 404** | — | No such tag |
| https://www.crazygames.com/c/construction | **HTTP 404** | — | No such category |

Additional tag probes, all **HTTP 404** on 2026-12-05 (so CrazyGames has no live tag page under these slugs): `/t/offroad`, `/t/tow-truck`, `/t/crane`, `/t/winch`, `/t/bridge`, `/t/building`, `/t/rescue`, `/t/towing`, `/t/engineering`. (Caveat: these were guessed slugs; a tag could exist under a different slug, e.g. `monster-truck` and `offroad-…` variants were not exhaustively enumerated. The `relatedTags` lists printed above name the tags CrazyGames itself links to from each page.)

Retrieved: 2026-12-05. PRIMARY (curl status codes).

### 1c. Driving category — https://www.crazygames.com/c/driving

- `<title>`: "Driving Games 🚗 Play on CrazyGames". Meta description: "Play the Best Online Driving Games for Free on CrazyGames, No Download or Installation Required. 🎮 Play Traffic Rider and Many More Right Now!"
- Section headings on page: "Driving Games", "Free Driving Games - Jump into the Action!", "Racing Games", "Casual Car Games", "Truck Games", "Parking Games", plus an FAQ ("What are the most popular Driving Games?", "What are the best Driving Games to play on mobile phones and tablets?", "What are some underrated Driving Games?", "What are Driving Games?").
- Related tags shown (verbatim names): Parking, Monster Truck, Car, Racing, Drifting, Bike, Tank, Dirt Bike, Police, Airplane, Minecraft, Basketball, 2 Player, Multiplayer, Point and Click, 3D, Match 3, Battle Royale, Soccer, Tower Defense.

`topGames` (15, in page order) — all figures verbatim from payload, lifetime totals:

| # | Title | Slug URL | Year | Likes | Plays | Mobile |
|---|---|---|---|---|---|---|
| 1 | Traffic Rider | https://www.crazygames.com/game/traffic-rider-vvq | 2025 | 1,494,210 | 73,817,147 | yes |
| 2 | PolyTrack | https://www.crazygames.com/game/polytrack | 2024 | 495,695 | 49,154,781 | yes |
| 3 | Racing Limits | https://www.crazygames.com/game/racing-limits | 2023 | 3,007,330 | 123,094,163 | yes |
| 4 | Grand Vegas Police Simulator | https://www.crazygames.com/game/grand-vegas-police-simulator | 2026 | 17,773 | 1,543,517 | yes |
| 5 | Case Simulator: Cars | https://www.crazygames.com/game/case-simulator-cars | 2026 | 46,453 | 3,985,360 | yes |
| 6 | Sky Riders | https://www.crazygames.com/game/sky-riders-buk | 2023 | 1,226,363 | 48,211,516 | yes |
| 7 | MX Offroad Master | https://www.crazygames.com/game/mx-offroad-master | 2023 | 842,728 | 36,267,072 | no |
| 8 | Rally Racer Dirt | https://www.crazygames.com/game/rally-racer-dirt | 2023 | 1,181,213 | 53,266,427 | yes |
| 9 | Demolition Derby 3 | https://www.crazygames.com/game/demolition-derby-3 | 2024 | 268,206 | 8,019,098 | no |
| 10 | Totally Legal Driving | https://www.crazygames.com/game/totally-legal-driving | 2026 | 4,020 | 236,127 | yes |
| 11 | Escape Road 3 | https://www.crazygames.com/game/escape-road-3 | 2026 | 38,874 | 1,956,070 | no |
| 12 | Night City Racing | https://www.crazygames.com/game/night-city-racing | 2023 | 938,494 | 29,542,175 | no |
| 13 | Police vs Thief: 1&2 Players | https://www.crazygames.com/game/police-vs-thief-1-2-players | 2026 | 10,793 | 708,898 | yes |
| 14 | SpeedBoy: Crazy Chase at Recess | https://www.crazygames.com/game/speedboy-crazy-chase-at-recess | 2026 | 3,461 | 181,741 | no |
| 15 | Drift Hunters | https://www.crazygames.com/game/drift-hunters | 2017 | 441,456 | 34,544,655 | no |

`topMobileGames` (10): Grand Vegas Police Simulator (17,773 / 1,543,517), Racing Limits (3,007,330 / 123,094,163), Case Simulator: Cars (46,453 / 3,985,360), Ramp Car VS Police: CHASE (140,227 / 9,222,484), PolyTrack (495,695 / 49,154,781), Real Car Driving (109,164 / 6,602,111), Madness Cars Destroy (90,465 / 6,323,996), Sports Car Championship (4,609 / 526,676), Obby: Car Crash Sandbox (18,065 / 1,454,232), Hustle & Drift in ZIL (36,787 / 2,939,640).

`linkBoostedGames` (3): PolyTrack, Moto X3M (515,445 / 55,401,697, 2018), Escape Road (188,116 / 8,965,835, 2025).

All "Driving" items: `categoryName = "Driving"`, `hasIap = false` on every record, CrazyGames Originals flagged: Racing Limits, Grand Vegas Police Simulator, Sky Riders, Rally Racer Dirt, Demolition Derby 3, Totally Legal Driving, Ramp Car VS Police: CHASE, Sports Car Championship.

### 1d. Physics tag — https://www.crazygames.com/t/physics

- `<title>`: "Physics Games 🕹️ Play on CrazyGames". Meta description: "Play the Best Online Physics Games for Free on CrazyGames, No Download or Installation Required. 🎮 Play Ragdoll Archers and Many More Right Now!"
- Section headings: "Physics Games", FAQ only. (No sub-genre sections.)
- Related tags (verbatim): Pixel, 2 Player, Classic, Battle, Puzzle, Platform, Educational, Minecraft, Car, Basketball, Bike, Monster Truck, Multiplayer, Point and Click, 3D, Drifting, Match 3, Battle Royale, Soccer, Parking.

`topGames` (15):

| # | Title | Slug URL | Category | Year | Likes | Plays | Mobile |
|---|---|---|---|---|---|---|---|
| 1 | Ragdoll Archers | https://www.crazygames.com/game/ragdoll-archers | Arcade | 2023 | 2,560,328 | 177,031,820 | yes |
| 2 | Smash Karts | https://www.crazygames.com/game/smash-karts | .io | 2020 | 1,746,852 | 105,957,975 | yes |
| 3 | Miami Rideout | https://www.crazygames.com/game/miami-rideout-edt | Adventure | 2026 | 14,623 | 1,646,055 | yes |
| 4 | 8 Ball Pool | https://www.crazygames.com/game/8-ball-pool-wyr | Sports | (none) | 246,428 | 21,528,902 | yes |
| 5 | Mini Golf Club | https://www.crazygames.com/game/mini-golf-club | Sports | 2021 | 249,597 | 21,162,869 | yes |
| 6 | Rocket Fling | https://www.crazygames.com/game/rocket-fling | Arcade | 2026 | 21,400 | 1,707,481 | yes |
| 7 | Slice Master | https://www.crazygames.com/game/slice-master | Arcade | 2024 | 1,104,146 | 77,815,830 | yes |
| 8 | Crazy Flips 3D | https://www.crazygames.com/game/crazy-flips-3d | Sports | 2021 | 565,079 | 28,919,307 | yes |
| 9 | Wood Screw: Bolts Puzzle | https://www.crazygames.com/game/wood-screw-bolts-puzzle | Puzzle | 2025 | 20,023 | 3,516,731 | yes |
| 10 | RocketGoal.io | https://www.crazygames.com/game/rocketgoal-io | .io | 2026 | 286,994 | 22,929,164 | yes |
| 11 | Basket Random | https://www.crazygames.com/game/basket-random | Sports | 2020 | 553,542 | 42,229,406 | yes |
| 12 | Build A Plane | https://www.crazygames.com/game/build-a-plane-xea | Simulation | 2026 | 12,316 | 708,731 | no |
| 13 | Bricks Breaker | https://www.crazygames.com/game/bricks-breaker | Arcade | 2022 | 8,521 | 1,730,182 | yes |
| 14 | Duck Playground 3D | https://www.crazygames.com/game/duck-playground-3d-jeb | Simulation | 2026 | 19,394 | 1,827,294 | yes |
| 15 | Who Dies Last? | https://www.crazygames.com/game/who-dies-last | Action | 2026 | 30,031 | 1,451,179 | yes |

`linkBoostedGames` (6): Smash Karts, 8 Ball Pool, Slice Master, Basket Random, Snow Rider 3D (72,091 / 4,751,525, 2025), Eggy Car (14,710 / 1,083,015, 2022).

Note: the "Physics" tag's top list is dominated by ragdoll / sports / casual-physics titles. The only build-and-test engineering-style entry visible in the top 15 is "Build A Plane" (Simulation, 2026, 12,316 likes, 708,731 plays, CrazyGames Original, desktop-only per `mobileFriendly:false`).

### 1e. Truck tag — https://www.crazygames.com/t/truck

- `<title>`: "Truck Games 🕹️ Play on CrazyGames". Meta description: "Play the Best Online Truck Games for Free on CrazyGames, No Download or Installation Required. 🎮 Truck Simulator: European Roads and Many More Right Now!"
- Section headings: "Truck Games", "Free Truck Driving Simulator Games Online", "Offroad Driving", "Truck Parking", "Tired of Driving Solo?", FAQ.
- Related tags (verbatim): One Button, Car, Physics, Ball, Drifting, Minecraft, Basketball, Bike, Monster Truck, 2 Player, Multiplayer, Point and Click, 3D, Match 3, Battle Royale, Soccer, Parking, Tower Defense, Zombie, FPS.

`topGames` (15):

| # | Title | Slug URL | Category | Year | Likes | Plays | Mobile |
|---|---|---|---|---|---|---|---|
| 1 | Truck Simulator: European Roads | https://www.crazygames.com/game/truck-simulator-european-roads | Simulation | 2026 | 87,417 | 5,908,025 | yes |
| 2 | Hustle & Drift in ZIL | https://www.crazygames.com/game/hustle-drift-in-zil | Driving | 2026 | 36,787 | 2,939,640 | yes |
| 3 | Offroad Island | https://www.crazygames.com/game/offroad-island | Driving | 2024 | 164,434 | 4,941,137 | no |
| 4 | Russian Car Driver ZIL 130 | https://www.crazygames.com/game/russian-car-driver-zil-130 | Simulation | 2018 | 114,935 | 11,126,545 | no |
| 5 | Offroad Life 3D | https://www.crazygames.com/game/offroad-life-3d | Driving | 2023 | 51,118 | 1,588,242 | no |
| 6 | DriveTown | https://www.crazygames.com/game/drivetown | Simulation | 2025 | 45,095 | 2,019,855 | no |
| 7 | Truck Simulator: Russia | https://www.crazygames.com/game/truck-simulator-russia | Simulation | 2020 | 144,637 | 7,657,047 | yes |
| 8 | Ultimate Truck Driving Simulator 2020 | https://www.crazygames.com/game/ultimate-truck-driving-simulator-2020 | Simulation | 2020 | 133,611 | 7,639,777 | no |
| 9 | Truck Driving Simulator Game | https://www.crazygames.com/game/truck-driving-simulator-game | Simulation | 2024 | 153,750 | 5,263,119 | no |
| 10 | Offroad Cargo Transport Truck | https://www.crazygames.com/game/offroad-cargo-transport-truck | Simulation | 2024 | 60,757 | 2,405,440 | no |
| 11 | Truck Simulator Real | https://www.crazygames.com/game/truck-simulator-real-qio | Simulation | 2025 | 35,179 | 2,077,937 | yes |
| 12 | Canyon Dozer | https://www.crazygames.com/game/canyon-dozer | Simulation | 2026 | 253 | 24,421 | yes |
| 13 | Offroad Masters Challenge | https://www.crazygames.com/game/offroad-masters-challenge | Driving | 2023 | 95,006 | 2,778,832 | no |
| 14 | Fire Truck Driving School | https://www.crazygames.com/game/fire-truck-driving-school | Simulation | 2024 | 19,094 | 820,740 | no |
| 15 | Big Euro Truck Driving | https://www.crazygames.com/game/big-euro-truck-driving | Simulation | 2024 | 34,430 | 1,032,531 | no |

`topMobileGames` (10): Hustle & Drift in ZIL, Truck Simulator: European Roads, Truck Simulator: Russia, Truck Simulator Real, Cargo Truck Driver Simulator (17,455 / 1,624,857, 2025), Just Park It 12 (12,706 / 1,604,486, 2020), The Cargo (12,393 / 1,715,256, 2021), American Truck Driver (12,079 / 575,081, 2024), Truck Space (17,309 / 1,781,870, 2022), Monster Truck Evolution (1,606 / 95,861, 2026).

CrazyGames Originals in the Truck top list: Russian Car Driver ZIL 130, DriveTown, Ultimate Truck Driving Simulator 2020, Offroad Cargo Transport Truck, Fire Truck Driving School, Big Euro Truck Driving.

Observation (facts only): every entry in the Truck top-15 is a driving / parking / cargo-transport simulator. **No entry in the Truck top-15 is a towing, recovery, winch or rescue game.**

### 1f. Simulation category — https://www.crazygames.com/c/sim

- HTTP 200, 227,633 bytes. Retrieved: 2026-12-05. PRIMARY.
- `<title>`: "Simulation Games 🕹️ Play on CrazyGames". Meta description: "Play the Best Online Simulation Games for Free on CrazyGames, No Download or Installation Required. 🎮 Play Bid Boss and Many More Right Now!"
- Related tags (verbatim): 3D, Car, Science, Logic, Animal, Management, Multiplayer, Adventure, Minecraft, Basketball, Bike, Monster Truck, 2 Player, Point and Click, Drifting, Match 3, Battle Royale, Soccer, Parking, Tower Defense.

`topGames` (15):

| # | Title | Slug URL | Year | Likes | Plays | Mobile | IAP |
|---|---|---|---|---|---|---|---|
| 1 | Bid Boss | https://www.crazygames.com/game/bid-boss | 2026 | 11,969 | 1,009,844 | yes | no |
| 2 | Airplane Flight Pilot Simulator | https://www.crazygames.com/game/airplane-flight-pilot-simulator | 2026 | 53,803 | 4,556,736 | yes | no |
| 3 | Country Life Meadows | https://www.crazygames.com/game/country-life-meadows | 2024 | 15,305 | 2,997,100 | no | yes |
| 4 | Forest Nothing | https://www.crazygames.com/game/forest-nothing | 2026 | 5,826 | 578,679 | yes | yes |
| 5 | Dig A Hole | https://www.crazygames.com/game/dig-a-hole-jav | 2026 | 551 | 28,800 | no | no |
| 6 | Bring Back the Lake | https://www.crazygames.com/game/bring-back-the-lake | 2026 | 1,762 | 143,719 | yes | no |
| 7 | Farland | https://www.crazygames.com/game/farland-farm-village | 2026 | 1,506 | 280,914 | no | yes |
| 8 | Hedgies | https://www.crazygames.com/game/hedgies | 2025 | 13,308 | 3,905,429 | yes | yes |
| 9 | Leaf Cleanup Simulator | https://www.crazygames.com/game/leaf-cleanup-simulator | 2026 | 1,544 | 70,410 | yes | no |
| 10 | Reboot Shop | https://www.crazygames.com/game/reboot-shop | 2026 | 3,888 | 362,398 | yes | no |
| 11 | Cornerlet | https://www.crazygames.com/game/cornerlet | 2026 | 16,466 | 1,231,381 | yes | no |
| 12 | Empire City | https://www.crazygames.com/game/empire-city | 2024 | 50,097 | 4,128,039 | yes | yes |
| 13 | Clean the Moon! | https://www.crazygames.com/game/clean-the-moon-spd | 2026 | 1,808 | 127,399 | yes | no |
| 14 | Potato Peeler Tycoon | https://www.crazygames.com/game/potato-peeler-tycoon | 2026 | 5,713 | 686,707 | yes | no |
| 15 | Papa's Cheeseria | https://www.crazygames.com/game/papas-cheeseria | 2015 | 129,394 | 4,017,103 | no | no |

`topMobileGames` (10) adds (not already listed above): Duck Playground 3D, Crown City (4,319 / 361,079, 2026), Realistic Car Parking (9,151 / 865,451, 2026), Bad Cat Prankster (160,307 / 11,204,242, 2025), Bus Simulator: EVO (107,276 / 7,247,743, 2026), plus Bid Boss, Forest Nothing, Cornerlet, Bring Back the Lake, Airplane Flight Pilot Simulator.

`linkBoostedGames` (2): Growden.io (343,616 / 21,756,721, 2025), Sprunki (851,723 / 30,323,601, 2024).

CrazyGames Originals in the Simulation top list: Bid Boss, Airplane Flight Pilot Simulator, Reboot Shop, Cornerlet (and Bad Cat Prankster in the mobile list).

Observation (facts only): the Simulation category's top 15 is dominated by tycoon / idle / farm / shop sims. The only vehicle titles in it are "Airplane Flight Pilot Simulator"; vehicle sims otherwise sit under the Driving category or the Truck tag. "Dig A Hole" (2026, 551 likes, 28,800 plays, desktop-only) is the nearest "operate heavy equipment" style entry. **No recovery / towing / winch title appears in the Simulation top 15 or top-mobile 10.**

### 1g. Caveats (required)

- Play counts shown on CrazyGames (`totalPlays`) are **cumulative lifetime totals**, not current traffic. A 2017 title (Drift Hunters, 34.5M) and a 2026 title (Truck Simulator: European Roads, 5.9M) are not directly comparable as "popularity today". The /hot page is the only list that claims recency ("blowing up in the last 24 hours").
- **Listing pages (hot / category / tag) expose likes and play counts but no rating.** Individual **game pages** do expose a rating (10-point `rating` plus `upvotes` / `downvotes`; see Task 2). On listing pages the `totalLikes` figure equals the game page's `upvotes` (checked: Truck Simulator: European Roads shows `upvotes 87417` on its game page). So "likes" on a listing = upvotes, **not** a net score and not a star rating.
- Ratings are not retention and not revenue. Nothing on these pages shows session length, returning users, or earnings.
- `hasIap` is a flag only; it says nothing about revenue.
- Listing order is CrazyGames' own merchandising (e.g. `linkBoostedGames` are explicitly boosted placements) and should not be read as a pure popularity rank.
- The /hot list is a snapshot of one moment (2026-12-05) and, per its own copy, reflects the last 24 hours; it will differ day to day.
- Category / tag sizes as shown on game pages (`gamesCount`): Driving 336, Simulation 530, Puzzle 669, Action 794, .io 143; tags: Truck 36, Boat 37, Sandbox 55, Physics 466, Car 444, 3D 1713, Building 234, Mobile 3027. (Verbatim from game-page payloads; these are catalogue sizes, not traffic.)

---

## Task 2 — Named browser competitors

How CrazyGames game pages were read: each game page embeds a `"game":{…}` JSON object (server-rendered). Fields quoted below (`rating`, `upvotes`, `downvotes`, `developer`, `addedOn`, `technology`, `loaderTypeLabel`, tags, `iosFriendly`/`androidFriendly`) are verbatim from that object. The page also emits schema.org `aggregateRating` with `bestRating: 10`. Gameplay text is from the listing page only (not played).

### 2.1 City Constructor — EXISTS (CrazyGames)

- URL: https://www.crazygames.com/game/city-constructor — HTTP 200. Retrieved: 2026-12-05. PRIMARY (official listing page).
- Developer (as shown): **FreePDA**
- Category: Simulation (`/c/sim`). Tags: Mobile, Car, Physics, **2D**, Mission.
- Rating: **8.2 / 10**; upvotes 21,314; downvotes 4,088 (sum 25,402).
- Technology: `unity`, loader "Unity 2022". Landscape.
- `addedOn: 2026-03-12`, `basicLaunchOn: 2026-02-20`. `hasIap: false`. (CrazyGames "Original" status is not indicated on game pages; the `isOriginal` field exists only in listing payloads, and City Constructor is not on any listing inspected.)
- Platform: `iosFriendly: true`, `androidFriendly: true`, `chromebookFriendly: true`, `safariFriendly: true` → desktop **and** mobile.
- Listing text (verbatim `metaDescription`): "Become a heavy machinery operator! In this game, you control excavators, cranes, trucks, and more to solve physics-based puzzles, transport cargo, and complete construction tasks."
- Presentation: tagged **2D** (so it is a 2D side-on machine puzzle game, not a 3D sandbox). No `descriptionRest` content.
- Controls (verbatim): "A = move left / D = move right / W = move up / S = move down / Arrow Keys = control the arm / Spacebar = grab / release / action / Tab = switch vehicle".
- Negative-review themes: **not available** — CrazyGames exposes only upvote/downvote counts, no review text. Downvote share = 4,088 / 25,402 ≈ 16% (derived arithmetic, not a site-stated figure).

### 2.2 Offroad Delivery — EXISTS (CrazyGames)

- URL: https://www.crazygames.com/game/offroad-delivery-uqn — HTTP 200. Retrieved: 2026-12-05. PRIMARY (official listing page). The slug carries a `-uqn` suffix; the bare `/game/offroad-delivery` redirects to `/c/driving`, so the page is only reachable via the suffixed URL (found via web search, then verified by direct fetch).
- Developer (as shown): **Denis Khopriachkov**
- Category: Driving (`/c/driving`). Tags: 3D, Car, Physics, Collect, Mission.
- Rating: **9.1 / 10**; upvotes 1,128; downvotes 111 (sum 1,239).
- Technology: `iframe` / "HTML5" (self-hosted build). `hasIap: false`. Cloud save.
- `addedOn: 2026-11-21`, `basicLaunchOn: 2026-10-29` — new release (2 weeks old at retrieval).
- Platform: `iosFriendly: false`, `androidFriendly: false`, `chromebookFriendly: true`, `safariFriendly: true` → **desktop only**.
- Listing text (verbatim): "The spring flood took out the bridge at Fox Ford. You have an old pickup, and the farmers need everything: seed, feed, fuel, spare parts, building supplies. Every delivery pays for upgrades and the new bridge."
- Feature list (verbatim): "Real off-road physics: Ruts, slop, hood-deep fords, river currents, boulders and logs. The truck bogs down, spins, drowns in water and bellies out." / "4 areas (Woodline, Bogs, Hills and Mountains): From dirt tracks to night switchbacks, rain and rope bridges." / "Cargo lives in the bed: Drums, sacks, crates and boards bang against the sides, straps and chains snap. Deliver fragile goods in one piece." / "Garage: 5 tyre types, engine, suspension, gearbox and gear (bull bar, snorkel, **winch**, light bar, canopy)." / "**Low range, diff locks, a winch and a tow truck when you're truly stuck.**" / "A bridge story, 7 farms and fresh orders every day." / "Keyboard controls, progress is saved."
- Controls (verbatim): "W / ↑ = gas; S / ↓ = brake and reverse; A / D or ← / → = steer; Space = handbrake; **E (hold) = winch to a tree ahead (once installed)**; L = low range; K = diff locks (once installed); **R = tow truck back onto the road**; P = pause; M = sound; Enter = menu buttons; Mouse = drag to orbit the camera, wheel to zoom".
- Negative-review themes: **not available** (no review text on CrazyGames). Downvote share = 111 / 1,239 ≈ 9% (derived).
- Relevance: here the winch is a single-key "winch to the tree ahead" self-recovery aid and the tow truck is an automatic reset — **no player-placed anchors/pulleys, no free cable control, and the goal is delivery, not recovery.**

### 2.3 Build & Drive — EXISTS (CrazyGames)

- URL: https://www.crazygames.com/game/build-drive-jnh — HTTP 200. Retrieved: 2026-12-05. PRIMARY (official listing page). (Found via web search, verified by direct fetch; bare `/game/build-and-drive` and `/game/build-drive` are HTTP 404.)
- Developer (as shown): **Antar Games**
- Category: Action (`/c/action`). Tags: Mobile, 3D, Car, Obby, Building, Physics, Obstacle.
- Rating: **8.8 / 10**; upvotes 9,420; downvotes 1,268 (sum 10,688). (A search snippet said "8.9/10 (~9,176 ratings)" — that is SECONDARY and differs slightly from today's page value; the page value is authoritative.)
- Technology: `unity`, loader "Unity 6". Landscape. `hasIap: false`. Cloud save.
- `addedOn: 2026-08-19`, `basicLaunchOn: 2026-07-27`, `lastFileUpdatedOn: 2026-08-24`.
- Platform: `iosFriendly: true`, `androidFriendly: true` → desktop **and** mobile.
- Listing text (verbatim): "Build your own car and put it to the test! In this game, you'll assemble a unique vehicle from different parts and complete obstacle-filled levels. Buy new components, install engines, wheels, and other elements to create a machine capable of handling any challenge." / "Every part affects how your car behaves: power, stability, and off-road capability."
- Controls (verbatim): "W, A, S, D — Move / drive the vehicle; Space — Jump; Enter — Start the run; E — Interact; F — Pick up an item; Hold Right Mouse Button — Control the camera; Mouse Wheel — Zoom the camera in/out; Number Keys — Switch items in the inventory; X — Enable part deletion mode; Building — Click on the building grid to place a part, then confirm the placement. Removing parts — Press X to enable deletion mode. Then click on the block you want to remove and confirm the deletion."
- Presentation: 3D, "Obby"-style (Roblox-like obstacle course) with a grid-based vehicle builder.
- Negative-review themes: **not available** (no review text on CrazyGames). Downvote share = 1,268 / 10,688 ≈ 12% (derived).
- Relevance: "build" = assembling the vehicle itself on a grid, then obstacle-course driving. No anchors, cables, winch or rescue.

### 2.4 Construct a Bridge — EXISTS (CrazyGames)

- URL: https://www.crazygames.com/game/construct-a-bridge — HTTP 200. Retrieved: 2026-12-05. PRIMARY (official listing page).
- Developer: **not shown** on the page (`developer` field absent).
- Category: Puzzle (`/c/puzzle`). Tags: Mobile, Car, Building, 2D, Logic, Mouse, Brain.
- Rating: **7.9 / 10**; upvotes 13,016; downvotes 5,098 (sum 18,114).
- Technology: `iframe` / "HTML5". `userProgressionSaveMessage: "disabled"`.
- `addedOn: 2018-10-15`, `basicLaunchOn: 2018-10-15`. Page text: "Release Date — October 2018".
- Platform (verbatim from page): "Web browser (desktop and mobile)"; `iosFriendly: true`, `androidFriendly: true`.
- Listing text (verbatim): "Construct a Bridge is a cool physics-based game in which you can put your engineering brain to the test. In each level, you will be required to build a bridge capable of withstanding the weight of a heavy truck passing across it. How you build your bridge is entirely up to you." And: "There are anchor points available in which you can draw lines between, these lines will create the actual structure of the bridge. Try different designs to find the strongest structure and let the truck pass safely across. If your bridge is not strong enough it will buckle under the weight of the truck and collapse."
- Features (verbatim): "10 levels to play"; "At each level, you are given money and can spend it to buy the bridge's parts".
- Controls (verbatim): "Use the left mouse button to play."
- Presentation: 2D bridge-building puzzle. Note: it uses the word "anchor points" but as fixed nodes for drawing struts, not placeable anchors.
- Negative-review themes: **not available** (no review text on CrazyGames). Downvote share = 5,098 / 18,114 ≈ 28% (derived).

### 2.5 Mechacraft.io — EXISTS (own site + itch.io + CrazyGames under a legacy slug + MiniPlay)

- Own site: https://mechacraft.io/ — HTTP 200, `<title>` "Mechacraft" (client-rendered app; only loading text "Waking up the world" is in the server HTML). Retrieved: 2026-12-05. PRIMARY but content thin.
- itch.io: https://jycerian.itch.io/mechacraft — HTTP 200. Retrieved: 2026-12-05. PRIMARY (developer's own store page).
  - `<title>`: "Mechacraft.io by jycerian". Status: **"In development"**. Platforms: HTML5. Author: jycerian. Genre: Simulation. Tags: 3D, Indie, Low-poly, Multiplayer, Physics, Vehicles. **Average session: "A few minutes"**. Languages: English. Inputs: Keyboard, Mouse. Multiplayer: "Server-based networked multiplayer". **AI Disclosure: "AI Assisted, Code"**. Price: Free.
  - Description (verbatim): "Build modular vehicles from blocks, wheels, engines, and more, then drive your creations in a physics sandbox. / Snap components together, connect logic gates, and experiment with different designs to see what you can create. Build cars, machines, strange contraptions, or anything your imagination allows. / With flexible building tools and physics-based driving, Mechacraft.io lets you design, test, and refine your creations in a playful engineering playground."
  - No numeric rating or download count is rendered in the server HTML of the itch.io page (not visible).
  - Comment section sample (only 2 comments visible, both from one user "sillytank_official", 1 day and 23 hours ago): a complaint that a new "vehicle editor" update is "SO HORRIBLE … BRING BACK THE TOOLS, BRING BACK THE CATALOG, ITS UNPLAYABLE", followed by "thanks … for removing the update!". This is a single user's comment, **not** a representative review theme; recorded only as evidence that a builder-UI change provoked a strong negative reaction.
- itch.io discovery event page: https://itch.io/e/45775343/jycerian-published-mechacraftio — HTTP 200. Text: "jycerian published a game 76 days ago". Retrieved: 2026-12-05. (So first published on itch.io roughly early October 2026.)
- CrazyGames: https://www.crazygames.com/game/evergate-ivu — HTTP 200. Retrieved: 2026-12-05. PRIMARY (official listing page). NOTE: the CrazyGames slug is `evergate-ivu` (legacy slug kept after the rename to Mechacraft.io). `/game/mechacraft-io` and `/game/mechacraft` are HTTP 404.
  - Name shown: "Mechacraft.io". Category: .io (`/c/io`). Tags: Sandbox (55 games), Mobile, 3D, Building (234), With friends, Logic, Multiplayer, Crafting.
  - Rating: **9.1 / 10**; upvotes 8,969; downvotes 939 (sum 9,908).
  - Developer: **not shown** (`developerId` present, `developer` name absent on the CrazyGames page; itch.io names the author as jycerian).
  - `addedOn: 2026-06-08`, `basicLaunchOn: 2026-03-18`, `lastSignificantUpdatedOn: 2026-10-23`. Loader: "Externally hosted (iframe)". `hasIap: false`.
  - Platform: `iosFriendly: true`, `androidFriendly: true` → desktop **and** mobile.
  - Controls (verbatim): "WASD = move; Shift = sprint; Space = jump; Mouse = look around; Left Click = place / interact; Right Click = remove; E = enter seat / activate; B = inventory; T (hold) = tool wheel; R = rotate block; 1 – 9, 0 = select hotbar slot".
  - Negative-review themes: **not available** (no review text). Downvote share = 939 / 9,908 ≈ 9% (derived).
- MiniPlay: https://www.miniplay.com/game/mechacraft-io — HTTP 200. Retrieved: 2026-12-05. THIRD-PARTY PORTAL page (neither developer nor CrazyGames). Shows "12,047 Plays" and "4.8 - 139 votes". Portal copy: "a vehicle-building sandbox game where you design machines from scratch by combining blocks, engines, wheels, and mechanical components … There are no set objectives or mandatory blueprints".
- WebGameDB claim from a search snippet ("~132 online, 24h peak ~210") — SECONDARY, not verified today.
- Relevance: free-form build-a-machine sandbox with physics driving. No rescue objective, no winch/cable.

### 2.6 Tidebound Salvage — EXISTS (CrazyGames) — closest analogue found

- URL: https://www.crazygames.com/game/tidebound-salvage — HTTP 200. Retrieved: 2026-12-05. PRIMARY (official listing page).
- Developer (as shown): **Semih Basa**
- Category: Driving (`/c/driving`). Tags: Mobile, 3D, Business, Physics, Boat, Casual.
- Rating: **9.2 / 10**; upvotes 1,971; downvotes 177 (sum 2,148).
- Technology: `iframe`, loader "Godot". Landscape. `hasIap: false`.
- `addedOn: 2026-11-10`, `basicLaunchOn: 2026-10-26`, `lastFileUpdatedOn: 2026-12-02` — i.e. a **new release (about 3 weeks old at retrieval) still being updated**.
- Platform: `iosFriendly: true`, `androidFriendly: true`, `chromebookFriendly: true`, `safariFriendly: true` → desktop **and** mobile.
- Listing text (verbatim): "Take command of a rugged salvage tugboat and build your own maritime recovery business! Explore a beautiful, atmospheric coastal world filled with misty islands, rocky channels, lighthouses, and remote harbours. Answer radio distress calls, locate valuable salvage, and use your powerful tow cable to recover drifting cargo and disabled vessels." / "Every job is a new challenge. Navigate changing weather, manage cable tension, protect your cargo, and deliver your haul safely to earn money and reputation."
- Features (verbatim): "Explore a coastal world with islands, hidden locations, and multiple harbours. / Recover drifting cargo, disabled boats, and valuable salvage. / **Master realistic towing, winching, and cable-tension mechanics.** / Complete contracts across different distances and weather conditions. / **Upgrade your engine, winch, tow line, and hull.** / Develop harbour facilities, including sonar and radar equipment. / Progress through maritime ranks and unlock new opportunities."
- Controls (verbatim): "W / S — Accelerate forward / reverse; A / D — Steer left / right; Mouse — Adjust the camera; **E / Left Mouse Button — Fire the tow cable; Q — Reel in the cable; Z — Pay out the cable; R — Release the tow cable**; Enter — Open the Harbour Office when available; P — Pause the game / close a menu".
- How-to (verbatim excerpt): "Move within cable range, attach your tow line, and carefully pull the cargo toward the marked delivery area. Control your speed and cable tension to avoid damage. Complete jobs to earn money, upgrade your tugboat, and explore new locations."
- Negative-review themes: **not available** (no review text on CrazyGames). Downvote share = 177 / 2,148 ≈ 8% (derived).
- Relevance to "Rescue Works": same fantasy (recovery business, winch/cable tension, contracts, upgrades) but on **water, with a single boat, no placeable anchors/pulleys/ramps and no land driving**.

### 2.7 Task 2 summary table

| Name | Exists? | Primary URL | Platform / view | Dev (if shown) | Rating (/10) | Votes | Added | Core loop (from listing text) |
|---|---|---|---|---|---|---|---|---|
| City Constructor | YES | https://www.crazygames.com/game/city-constructor | desktop + mobile, 2D | FreePDA | 8.2 | 25,402 | 2026-03-12 | Operate excavators/cranes/trucks to solve physics puzzles |
| Offroad Delivery | YES | https://www.crazygames.com/game/offroad-delivery-uqn | desktop only, 3D | Denis Khopriachkov | 9.1 | 1,239 | 2026-11-21 | Deliver cargo by pickup over mud/fords; winch-to-tree + auto tow truck when stuck |
| Build & Drive | YES | https://www.crazygames.com/game/build-drive-jnh | desktop + mobile, 3D | Antar Games | 8.8 | 10,688 | 2026-08-19 | Assemble a car on a grid, drive obstacle courses |
| Construct a Bridge | YES | https://www.crazygames.com/game/construct-a-bridge | desktop + mobile, 2D | not shown | 7.9 | 18,114 | 2018-10-15 | Draw struts between fixed anchor points so a truck can cross (10 levels) |
| Mechacraft.io | YES | https://www.crazygames.com/game/evergate-ivu · https://jycerian.itch.io/mechacraft · https://mechacraft.io/ | desktop + mobile, 3D | jycerian (itch) / not shown (CG) | 9.1 | 9,908 | 2026-06-08 (CG) | Build modular vehicles from blocks/wheels/engines, drive in physics sandbox |
| Tidebound Salvage | YES | https://www.crazygames.com/game/tidebound-salvage | desktop + mobile, 3D | Semih Basa | 9.2 | 2,148 | 2026-11-10 | Tugboat recovery business: fire / reel in / pay out tow cable, manage cable tension, upgrades |

"Votes" = upvotes + downvotes as shown on the game page (simple sum, computed here). "Rating" = the page's `rating` field (schema.org `bestRating` 10). "Core loop" is from listing text, not from play. Poki was not needed to establish existence for any of the six (all six are on CrazyGames), so Poki was not checked for these names (see Not verified).

Additional facts for Task 2:
- All six are free to play on CrazyGames and all six show `hasIap: false`.
- Closest to the "anchors/pulleys + winch + drive" concept among the six: **Tidebound Salvage** (real winch/cable-tension control, but maritime, no placeable rigging) and **Offroad Delivery** (land truck with a winch, but one-key self-recovery, no rigging). Neither has player-placed anchors or pulleys.
- A related CrazyGames listing worth noting (seen while checking): **Build A Plane** — https://www.crazygames.com/game/build-a-plane-xea — Simulation, 2026, 12,316 likes, 708,731 plays, CrazyGames Original, desktop-only (from the /t/physics `topGames` payload; PRIMARY listing data; game page not fetched).
- Tech mix observed on the game pages fetched: Unity 6 (Build & Drive, Truck Simulator: European Roads), Unity 2022 (City Constructor), Godot (Tidebound Salvage), plain HTML5/iframe (Offroad Delivery, Construct a Bridge), external iframe (Mechacraft.io). So both Unity WebGL and Godot web builds are live on CrazyGames today (the Godot version is not stated on the page).

---

## Task 3 — Steam reference titles

Method: each store page was fetched directly (`https://store.steampowered.com/app/<id>/?cc=us`, USD, anonymous session). All four returned HTTP 200. Verbatim fields below come from the page HTML. Note on review wording: Steam's anonymous store page headlines the **English-language** review summary ("English Reviews: …"), and shows a separate "Recent Reviews" (last 30 days) figure. The **all-language total is not rendered** on the anonymous page and Steam's JSON reviews endpoint (`/appreviews/<id>?json=1`) answered with a 302 redirect to the store front from this network, so all-language totals could not be retrieved. Steam response header on the fetch: `Date: Sat, 05 Dec 2026 10:55:48 GMT`.

### 3.1 RoadCraft — EXISTS

- URL fetched: https://store.steampowered.com/app/2104890/?cc=us (HTTP 200). Named URL from search: https://store.steampowered.com/app/2104890/RoadCraft . Retrieved: 2026-12-05. PRIMARY.
- Developer: **Saber Interactive**. Publisher: **Focus Entertainment**.
- Release date (as shown): **May 20, 2025**.
- Price: **$39.99 USD** (`itemprop="price" content="39.99"`, `priceCurrency USD`; no discount on the base game at retrieval).
- Review summary as shown: "**English Reviews: Mostly Positive (7,047)** - 71% of the 7,047 user reviews for this game are positive." Recent: "**75% of the 305 user reviews in the last 30 days are positive**" (label "Mostly Positive").
- Tags (20, verbatim order): Simulation, Building, Driving, Physics, Online Co-Op, Adventure, Automobile Sim, Multiplayer, Automation, Nature, Exploration, Co-op, Destruction, Transportation, Immersive Sim, Realistic, 3D, Modern, Base Building, Controller.
- **Demo: YES** — the page has a demo button (`id="demoGameBtn"`) for "RoadCraft Demo", app 3456580. (Search snippet: a demo was shown at Steam Next Fest before launch — SECONDARY.)
- Platform labels: Windows only; Single-player, Online Co-op, Cross-Platform Multiplayer, Steam Achievements, Steam Trading Cards, Steam Cloud, Family Sharing.
- DLC listed by Steam store search (PRIMARY, `api/storesearch`, USD): RoadCraft - Foundations Expansion $14.99; RoadCraft - Reclaim Expansion $14.99; RoadCraft – Crawler Pack $5.99; RoadCraft – Timberworks Pack $5.99.
- Core loop (from page text, not played): "You run a disaster recovery company, specialized in restoring sites devastated by natural disasters." You use heavy construction machinery to "clear debris and replace faulty equipment, rebuild roads and bridges damaged by weather, deploy resource convoys to produce new reconstruction materials". Machines "handle each object with realistic physics, accounting for their mass and size"; you use bulldozer, heavy transporter, fixed/gantry cranes, cable layer, paver and roller; "Unlock over 40 vehicles as you progress through the story-driven campaign".
- Negative-review pain points (SAMPLE: first page of "top rated" negative English reviews on https://steamcommunity.com/app/2104890/negativereviews/?browsefilter=toprated&filterLanguage=english , 9 cards, retrieved 2026-12-05; this is a sample, not a statistic):
  1. Save-file breakage tied to road building — "It has a fundamental game breaking bug that breaks save files once the hit a certain size … because of, of all things, laying roads" (270 people found helpful, 141.1 hrs); a second review reports "ALL of the pavement disappeared" in multiplayer after "OVER A YEAR" (160 helpful, 130.8 hrs); a third: "a single button press in the menu with no confirmation will delete your progress with no way to restore" (210 helpful, 1.9 hrs).
  2. Repetitive / linear missions and lost exploration/progression versus SnowRunner — "Missions are linear and very repetitive, controls have been dumbed down" (973 helpful, 20.8 hrs); "after that it feels like you are repeating the same missions all the time" (167 helpful, 162.3 hrs).
  3. DLC pricing — "The 2 new regions … are equal in price to the base game" (154 helpful, 115.9 hrs).
  4. Wheel / multi-device input not supported — "I have a wheel and pedals … I can only use one of them at a time" (257 helpful, 0.8 hrs).
  5. Limited interaction with the environment; tedious road-building — "The heavy equipment selection is limited and can interact with a very small portion of the environment" (346 helpful, 27.1 hrs).
  6. Weak onboarding — "I felt very lost in very beginning the guidance to start wasn't very good" (167 helpful, same review as #2).
  7. Bugs/performance and platform issues (e.g. "unplayable on SteamOS", 207 helpful).

### 3.2 SnowRunner — EXISTS

- URL fetched: https://store.steampowered.com/app/1465360/?cc=us (HTTP 200). Retrieved: 2026-12-05. PRIMARY.
- Developer: **Saber Interactive**. Publisher: **Focus Entertainment**.
- Release date (as shown, Steam): **May 17, 2021**.
- Price: **$29.99 USD** (no discount on the base game at retrieval).
- Review summary as shown: "**English Reviews: Very Positive (19,833)** - 89% of the 19,833 user reviews for this game are positive." Recent: "**94% of the 1,067 user reviews in the last 30 days are positive**".
- Tags (20): Simulation, Automobile Sim, Multiplayer, Driving, Adventure, Exploration, Realistic, Open World, Sandbox, First-Person, Third Person, Snow, Atmospheric, Physics, Immersive Sim, Racing, Nature, ATV, Team-Based, PvE.
- **Demo: NO** demo button on the page.
- Platform labels: Windows, macOS; Single-player, Online Co-op, Remote Play on Phone/Tablet, etc.
- DLC visible in store search (PRIMARY, USD): Season 19: Research & Restore $6.99; Dragon Wagons Dual Pack $5.99; The Mastodon $3.99; The Atom $3.99; Crocodile Pack $3.99.
- Core loop (from page text): "SnowRunner puts you in the driver's seat of powerful vehicles as you conquer extreme open environments with the most advanced terrain simulation ever". "Overcome mud, torrential waters, snow, and frozen lakes powered by … terrain physics engine"; 40 licensed vehicles (Ford, Chevrolet, Freightliner); upgrades such as snorkel and chain tires; missions solo or with up to 3 friends.
- Negative-review pain points (SAMPLE, same method, 9 cards, retrieved 2026-12-05):
  1. DLC monetisation — "The amount of DLC that is not included in the year pass or the year 2 pass is ridiculous" (859 helpful, 156.1 hrs); "the 48 DLC's might suggest. several which are not part of any kind of season pass. Those conveniently include some of the most useful and powerful trucks" (153 helpful, 35.0 hrs). (The "48" is the reviewer's own count, not verified.)
  2. Emptiness / weak payoff — "There's not another soul in this game, no npc's … You'll spend HOURS hauling cargo across the map only to get a one sentence thank you" (123 helpful, 167.1 hrs).
  3. No manual gearbox and poor wheel support; console-first feel — "The lack of manual shifting and poor wheel support really ruin the game" (126 helpful, 79.0 hrs).
  4. Multiplayer progression — "the multiplayer is pointless when only 1 player progresses" (same review).
  5. Corporate/controversy reviews (Saber CEO comments about AI; not about gameplay) — 312, 125 helpful.
  6. Physics regression versus MudRunner claimed by one reviewer (122 helpful, 134.1 hrs) — opinion.

### 3.3 Teardown — EXISTS

- URL fetched: https://store.steampowered.com/app/1167630/?cc=us (HTTP 200). Retrieved: 2026-12-05. PRIMARY.
- Developer: **Tuxedo Labs**. Publisher: **Tuxedo Labs**.
- Release date (as shown): **Apr 21, 2022** (1.0; the game had an earlier Early Access period — not shown on the page today).
- Price: **$29.99 USD** (no discount at retrieval). Metascore shown by store search: 80.
- Review summary as shown: "**English Reviews: Overwhelmingly Positive (77,478)** - 95% of the 77,478 user reviews for this game are positive." Recent: "**96% of the 1,340 user reviews in the last 30 days are positive**".
- Tags (20): Destruction, Physics, Sandbox, Voxel, Multiplayer, Heist, Singleplayer, Indie, First-Person, Replay Value, Co-op, Mod, Co-op Campaign, 3D, Simulation, Action, Driving, Realistic, Puzzle, Online Co-Op.
- **Demo: NO** demo button on the page.
- Platform labels: Windows; Single-player, Online PvP, Online Co-op, Steam Workshop, Includes level editor, Remote Play on Tablet.
- DLC visible in store search (PRIMARY, USD): Folkrace $7.99; Time Campers $7.99; Relics of Barkuna $7.99; The Greenwash Gambit $7.99.
- Core loop (from page text): "Plan and execute the perfect heist in a fully destructible world … anything can be broken, moved, or turned into a shortcut." Features: "Fully destructible voxel environments", "Realistic physics, fire, smoke, water, debris, and vehicles", campaign with 40 missions, sandbox mode, thousands of mods.
- Negative-review pain points (SAMPLE, 9 cards): almost entirely **post-acquisition monetisation**, not gameplay — a season pass and paid DLC introduced after Saber Interactive's involvement ("Season pass … THAT COSTS AS MUCH AS THE GAME ITSELF", 64 helpful; "season pass is priced like this is a AAA game", 91 helpful), an EULA added after purchase (145 helpful), modding breakage and a console-oriented UI (39 helpful). Typical quote: "Not because the game is not fun or good, but because of them."

### 3.4 Poly Bridge 3 — EXISTS

- URL fetched: https://store.steampowered.com/app/1850160/?cc=us (HTTP 200). Retrieved: 2026-12-05. PRIMARY.
- Developer: **Dry Cactus**. Publisher: **Dry Cactus**.
- Release date (as shown): **May 30, 2023**.
- Price: **$19.99 USD** (no discount at retrieval).
- Review summary as shown: "**English Reviews: Overwhelmingly Positive (1,515)** - 96% of the 1,515 user reviews for this game are positive." Recent: "**90% of the 32 user reviews in the last 30 days are positive**".
- Tags (16): Simulation, Puzzle, Building, Physics, 3D, Cartoon, Colorful, Level Editor, Singleplayer, Stylized, Crafting, Funny, Moddable, Sandbox, Casual, Multiplayer.
- **Demo: NO** demo button on the page.
- Platform labels: Windows, macOS, Linux; Includes level editor, Steam Workshop, Steam Leaderboards.
- DLC visible in store search: Poly Bridge 3 Soundtrack $4.99.
- Core loop (from page text): "Poly Bridge 3 is a puzzle game where building bridges is key. Get vehicles to their destination by testing your engineering and problem solving skills." Open World Campaign "with a dozen worlds and 100+ new levels", Sandbox mode, Steam Workshop community levels, "Our custom physics engine gives total control, reliability, and accuracy to your bridges."
- Negative-review pain points (SAMPLE, 9 cards; note the low helpful counts — 18 max):
  1. Jump/ramp levels feel like trial-and-error — "Jumps are an infuriatingly unfun gameplay loop because there isn't any feedback that can help you do better … minute adjustments ad infinitum" (4 helpful, 21.4 hrs).
  2. "It's a puzzle game at heart", not a free-form building game — "There wasn't a lot of freedom in approach" (18 helpful, 5.4 hrs).
  3. Easier than Poly Bridge 2, budgets too generous, "very underwhelming" (34 helpful, 23.1 hrs).
  4. Repetition / little new versus the previous game — "fun for the first 2 hours but after that it gets very repetitive" (4 helpful, 7.1 hrs); "the only difference is that you can now place 'foundations', a user placeable red anchor" (6 helpful, 13.0 hrs).
  - A positive note inside a negative review: "PROS + Movable anchor points" (3 helpful, 58.7 hrs). (Relevant: player-placeable anchors are an explicit selling point in this genre.)

### 3.5 Task 3 summary table

| Title | App ID | Dev / Pub | Release | Price (USD) | Review summary as shown (English) | Recent (30 d) | Demo | Tags (first 6) |
|---|---|---|---|---|---|---|---|---|
| RoadCraft | 2104890 | Saber Interactive / Focus Entertainment | May 20, 2025 | $39.99 | Mostly Positive (7,047) — 71% | 75% of 305 | YES | Simulation, Building, Driving, Physics, Online Co-Op, Adventure |
| SnowRunner | 1465360 | Saber Interactive / Focus Entertainment | May 17, 2021 | $29.99 | Very Positive (19,833) — 89% | 94% of 1,067 | no | Simulation, Automobile Sim, Multiplayer, Driving, Adventure, Exploration |
| Teardown | 1167630 | Tuxedo Labs / Tuxedo Labs | Apr 21, 2022 | $29.99 | Overwhelmingly Positive (77,478) — 95% | 96% of 1,340 | no | Destruction, Physics, Sandbox, Voxel, Multiplayer, Heist |
| Poly Bridge 3 | 1850160 | Dry Cactus / Dry Cactus | May 30, 2023 | $19.99 | Overwhelmingly Positive (1,515) — 96% | 90% of 32 | no | Simulation, Puzzle, Building, Physics, 3D, Cartoon |

---

## Task 4 — Close-genre check: towing / winch / cable-physics / recovery games (2024–2026)

Every item below was verified by fetching the linked page today unless marked otherwise. "Closeness" is my assessment against the concept *place anchors/pulleys + winch with real cable physics + drive a recovery truck to rescue stranded vehicles*.

### 4.1 Candidates found so far (search term: "winch physics game browser")

**(1) Tidebound Salvage — CrazyGames, 2026.** https://www.crazygames.com/game/tidebound-salvage — PRIMARY. (Full record in Task 2.) Rating 9.2, 2,148 votes; dev Semih Basa; Godot; desktop + mobile; added 2026-11-10. One line: pilot a salvage tugboat, fire / reel in / pay out a tow cable, manage cable tension, complete recovery contracts, upgrade winch and tow line. Closeness: **HIGH** on winch/cable feel and the "recovery business" loop; **LOW** on rigging — single boat, water, no placeable anchors/pulleys/ramps, no land driving.

**(2) Offroad Delivery — CrazyGames, 2026.** https://www.crazygames.com/game/offroad-delivery-uqn — PRIMARY. Rating 9.1, 1,239 votes; dev Denis Khopriachkov; HTML5; desktop only; added 2026-11-21. One line: deliver cargo by pickup through mud and fords; winch (E, hold) pulls to "a tree ahead", tow-truck key (R) resets you when stuck. Closeness: **MEDIUM** — land truck + winch exists, but it is a one-key self-recovery aid; no rigging, and the goal is delivery not rescue.

**(3) Ridgebound — CrazyGames, 2026.** https://www.crazygames.com/game/ridgebound — PRIMARY (game page). Rating 9.2; upvotes 3,872; downvotes 347 (sum 4,219). Category Driving; tags Sandbox, Mobile, 3D, Relaxing, Car, Physics, With friends, Multiplayer, Collect. HTML5; desktop + mobile; `addedOn 2026-10-25`, `lastSignificantUpdatedOn 2026-11-17`; `hasIap: false`; developer not shown. Listing text (verbatim): "Ridgebound is an open-world off-road driving adventure where you can explore a huge island … Drive wherever you want, discover new locations, complete challenges, find hidden relics and supply caches, and earn coins as you explore." / "Use low-range gears to tackle steep climbs and mud, **attach your winch to trees and rocks when you get stuck**, and use boost to power across difficult terrain." Controls (verbatim excerpt): "Q = Attach / release winch; G = Toggle low-range gears; R = Flip upright / reset vehicle; Shift = Boost". Closeness: **MEDIUM-LOW** — off-road driving with a self-recovery winch; open-world collectathon, no rescue objective or rigging.

**(4) Winch It! — Planet 221B (browser, own site).** https://planet221b.com/games/winch-it/ — HTTP 200. PRIMARY (studio's own page). Page text (verbatim): "Physics-based casual game · Winch It! · Desktop · Phone · Play Winch It! · Operate powerful winches, hook cables onto objects, and pull them through challenging obstacles. Complete jobs, earn coins, and upgrade your equipment. · Cable-pulling physics · Complete jobs · Equipment upgrades". Studio: "Planet 221B. Independent game studio. Games for mobile, PC and browser." No rating, play count or release date visible on the page. Closeness: **MEDIUM** — the core verb is winch + cable on objects, with jobs and upgrades; presented as a casual game, no driving or rescue of vehicles.

**(5) Winching Simulator — Tristan Edwards (browser, own site; game jam).** https://tristedw.ca/winching-simulator/ — HTTP 200. PRIMARY (author's own page). Meta (verbatim): "Physics based off road recovery game built solo in 12 hours for a game jam with Unity, playable right in the browser. Made by Tristan Edwards." The page loads a Unity WebGL build. No rating, play count or date shown. (A search snippet said "three days"; the page itself says 12 hours — page is authoritative.) Closeness: **HIGH on theme** (literally "off road recovery" with winching), but a 12-hour jam project, so content depth is minimal.

**(6) WINCH IT OUT — Steam, 2024.** https://store.steampowered.com/app/2956360/?cc=us — HTTP 200. PRIMARY. Developer / Publisher: **ARASLANIX**. Release date: **Oct 22, 2024**. Price: **$0.99 USD** (page title "Save 80% on WINCH IT OUT on Steam"; list price $4.99). Review summary as shown: "**All Reviews: Positive (13)** - 84% of the 13 user reviews for this game are positive." **Demo: YES** — "WINCH IT OUT Demo" (app 2974200). Tags (20): 2D, Offroad, Driving, Difficult, Physics, Racing, Singleplayer, Precision Platformer, Sports, Indie, Motocross, 2D Platformer, Simulation, Platformer, Automobile Sim, Atmospheric, Arcade, ATV, Puzzle, Relaxing. Platforms: Windows, Linux. Page text (verbatim): "This is a Hardcore, Physics-based, Driving Platformer." "Each Car comes with a special set of abilities … From your trusty Winch to Boost, Dash, Chain, Glide"; manual transmission; solo developer, a fan of "Mudrunner, Trials, and the old motocross games from the Flash era". Closeness: **LOW-MEDIUM** — 2D side-on driving platformer where the winch is an ability, not a simulation.

**(7) Build A Plane — CrazyGames, 2026.** https://www.crazygames.com/game/build-a-plane-xea — PRIMARY. Rating 9.1; upvotes 12,316; downvotes 1,226 (sum 13,542). Developer: **Ninjaking**. Category Simulation; tags Sandbox, 3D, Building, Physics, Logic, Mouse, Airplane. Unity 6; **desktop only** (`iosFriendly: false`, `androidFriendly: false`); `addedOn 2026-07-20`, `lastSignificantUpdatedOn 2026-11-30`; `hasIap: false`. Listing text (verbatim): "Build A Plane is a physics-based vehicle building sandbox. Combine blocks to build planes, cars, rockets, and any strange contraption you can imagine. Then put your creation to the test across a variety of physics-based levels, or experiment freely in Sandbox Mode." / "Build A Plane is in active development, with new levels, building blocks, and additional content planned for future updates." Closeness: **LOW** on theme (no rescue), but **relevant as a benchmark**: a Unity 6, desktop-only, physics build-and-test sandbox holding a 9.1 rating — the closest CrazyGames analogue to a "physics engineering puzzle" product.

**(8) Mechacraft.io — CrazyGames / itch.io, 2026.** https://www.crazygames.com/game/evergate-ivu · https://jycerian.itch.io/mechacraft — PRIMARY. Rating 9.1, 9,908 votes; desktop + mobile. One line: build modular vehicles from blocks, wheels, engines and logic gates, then drive them in a physics sandbox. Closeness: **LOW** — sandbox building, no rescue or cable.


### 4.2 Additional candidates (further search terms + portal tag pages)

**(9) Working Load: Tactical Dispatch — itch.io, 2026. THE CLOSEST CONCEPT MATCH FOUND ANYWHERE.**
- URL: https://backplane-studios.itch.io/working-load-tactical-dispatch — HTTP 200. Retrieved: 2026-12-05. PRIMARY (developer's own store page).
- Found via: itch.io tag page https://itch.io/games/html5/tag-towing (HTTP 200).
- `<title>`: "Working Load: Tactical Dispatch by Backplane Studios". **Published: "18 November 2026 @ 02:48 UTC"** (shown as "17 days ago"). Status: **"In development"**. Platforms: HTML5. Author: Backplane Studios. Genre: Simulation. **Made with: Blender, Three.js**. Tags: Controller, heavy-equipment, Physics, Tactical, **Top-Down**, towing, Vehicles. **Average session: "A few minutes"**. Languages: English. Inputs: Keyboard, Gamepad (any). **AI Disclosure: "AI Assisted, Code, Graphics, Text"** — page text: "Coding and scenario text formatting were built with AI-assisted development tools; all 3D vehicle models are standard/hand-configured assets. Tactical UI layouts are AI generated". Price: Free. **No rating shown** (no ratings yet on the page). No comment visible.
- Description (verbatim excerpts): "**an overhead tactical heavy-recovery and fleet dispatch simulator** … managing DOT rotation standing, lender repo patrols, compliance heat, and complex roadside recoveries." / "You start on Day 1 with $5,000, a single 1-ton wheel-lift snatcher in Bay 1, and zero digital rigging sensors. **Every winch line has a real Working Load Limit (WLL), every roadside tree or bollard has a finite holding threshold**, and pulling an 80,000-lb bogged reefer sideways without planting your outriggers will drag or tip your truck right into the ditch with it." / "**Real Rigging & Winch Physics:** Route single lines or **2:1 snatch blocks off trees, guardrails, and rock-bolt deadmen**. Hook solid frame/axle lugs instead of sheet-metal bumpers, watch cable strain and center-of-gravity shift, and feather drum tension before a shear pin snaps." / "Tandem Two-Truck Pulls & AI Assist: Stage two company rigs on heavy calls (Tab to hot-swap seats while background winches hold load)". / "Work up from a 1-Ton Wheel-Lift Snatcher and 26K Medium Rollback to a 35-Ton Dual-Winch Heavy Wrecker and 50-Ton 360° Tri-Axle Rotator." / "Progressive Telemetry ("Rigging Sense"): Spend Research Points earned from clean recoveries to unlock inline load cells, … lug/anchor integrity readouts, and live stability polygons". / "**Runs 100% in-browser** with automatic local saves (plus JSON save export/import in the header bar)."
- Controls (verbatim excerpt): "Drive / Steer: W A S D or Arrow Keys · Parking Brake: Space · Outriggers: O · Wheel-Lift Hitch: H · Amber Lightbar: L · Flare Cones: C … Boom Control: Q / E Slew · R / F Extend/Retract · T / G Pitch · **Winching: 1 / 2 Select Drum (click casualty lug or roadside anchor to rig) · Hold Z / X Reel In / Out** · Switch Rigs: Tab". Full Xbox/gamepad support.
- Presence elsewhere: Steam store search "working load" → 0 results; CrazyGames `/game/working-load-tactical-dispatch` and `/game/working-load` → HTTP 404 (guessed slugs; so not found on CrazyGames).
- Closeness: **VERY HIGH on mechanics** — it literally has player-rigged lines and 2:1 snatch blocks (pulleys) off trees / guardrails / deadman anchors, winch drums with reel in/out, cable strain, load limits, heavy wreckers, rescue contracts and a progression economy. **Different in presentation: top-down / overhead view (tag "Top-Down") rather than a third-person 3D chase camera**, "in development", average session "a few minutes", 17 days old, unrated.

**(10) Hold My Winch! — Steam, unreleased (2027).**
- URL: https://store.steampowered.com/app/4116630/?cc=us — HTTP 200. Retrieved: 2026-12-05. PRIMARY. Page flag `"is_coming_soon":1`.
- Developer / Publisher: **IMarin Labs**. Release date as shown: **2027** ("Release 2027"). **No price** yet. Review summary as shown: "**All Reviews: No user reviews**". No demo button. Tags: Multiplayer, Adventure, Online Co-Op, Co-op, Driving, Funny, Action, Physics, Character Customization, Exploration, Action-Adventure, Offroad.
- Page text (verbatim): "A co-op survival adventure about driving, climbing, and winching your way across a deadly island to reach & repair its antenna." / "Your vehicle's got front and rear winches — use them to drag your crew through brutal terrain." / "Use your vehicle's front and rear winches to pull obstacles, **recover the car**, and stop it from disappearing down the mountain when things go bad."
- Closeness: **HIGH on the "drive + winch + recover your own vehicle" fantasy** (co-op survival framing, not rescue contracts; no mention of placeable anchors/pulleys on the page). Not yet released.

**(11) Tow N Go — CrazyGames, 2023 (just outside the window; included as the only "tow truck" hit).**
- URL: https://www.crazygames.com/game/tow-n-go — HTTP 200. PRIMARY. Rating **9.4**; upvotes 17,538; downvotes 1,586 (sum 19,124). Developer: **Kwalee Ltd**. Category Arcade; tags One Button, Truck, Avoid, 3D, Top-Down, Car, Collect. Unity 2022. `addedOn 2023-07-13`. Web build is desktop-only (`iosFriendly: false`). Control (verbatim): "Hold the left mouse button to move and release it to stop." Page text: "Your mission is to tow cars parked in 'No parking' areas and collect as many as you can at once." Release: "July 2022 (Android and iOS) / July 2023 (WebGL)".
- Closeness: **LOW** — one-button arcade top-down collect-the-cars; relevant only as evidence that a "tow truck" theme holds a 9.4 rating with 19k votes on CrazyGames.

**(12) Tow Truck — Steam, 2024.** https://store.steampowered.com/app/2943350/?cc=us — PRIMARY. Developer / Publisher: **Hardi**. Release **May 10, 2024**. Price **$39.99 USD**. Review summary as shown: "**All Reviews: 9 user reviews** - Need more user reviews to generate a score". No demo. Tags: Racing, Casual, Automobile Sim, Arcade, Exploration, 3D, Cute, Indie, Linear… Page text: "Tow Truck is a 3D car game … Your task is to quickly arrive at the scene of the accident and repair the damaged car." Closeness: **LOW** (arcade, deadline-driven); notable only for a $39.99 list price with 9 reviews.

**(13) Auto Tow Truck Simulator — Steam, 2023.** https://store.steampowered.com/app/2715660/?cc=us — PRIMARY. Developer: **Auto DEVs**. Release **Dec 13, 2023**. Price **$0.74 USD** (page title "Save 85%"; list $4.99). Review summary: "**All Reviews: 7 user reviews** - Need more user reviews to generate a score". No demo. Closeness: **LOW** (level-based arcade towing).

**(14) SPACE TOW TRUCK — Steam, 2021.** https://store.steampowered.com/app/1273600/?cc=us — PRIMARY. Developer / Publisher: **Eric Laflamme**. Release **Jul 29, 2021**. Price **$9.99 USD**. Review summary: "**All Reviews: Positive (15)** - 100% of the 15 user reviews for this game are positive." **Demo: YES** ("SPACE TOW TRUCK Demo", app 1627070). Educational physics puzzle made by "a physics teacher". Closeness: **LOW** (space, gravity/orbit puzzles) — outside the 2024–2026 window.

Not relevant / excluded after checking: **Midnight Crane** (Steam 3841220, Dekaizen Studios, Oct 28 2025, $7.99, "Very Positive (85)") is a claw-machine psychological-horror game, not a crane simulator. **Repo Runner** (itch.io, tarngerine, 2017 jam, PICO-8, "Rated 4.0 out of 5 stars (1 total ratings)") is an 8-year-old 8-bit repo game. **Deadbolt Salvage** (https://deadboltsalvagegame.itch.io/deadbolt-salvage , published 5 days ago, 2D, "AI Assisted, Code") is a 2D salvage-yard management game ("Pull parts, drain fluids, and recover engines") — no driving or winching.

### 4.3 Portal tag censuses (how crowded is this niche?)

| Portal / tag | URL | Result count | What is there |
|---|---|---|---|
| itch.io HTML5 + "winch" | https://itch.io/games/html5/tag-winch | **0 results** ("Everything else tagged winch (0 results)") | nothing |
| itch.io HTML5 + "towing" | https://itch.io/games/html5/tag-towing | **2 results** | Repo Runner (2017 jam), Working Load: Tactical Dispatch (2026) |
| itch.io HTML5 + "tow-truck" | https://itch.io/games/html5/tag-tow-truck | **2 results** | Tow Boss - Beach Patrol; Midnight Repo ($4.99) |
| itch.io HTML5 + "cable" | https://itch.io/games/html5/tag-cable | **5 results** | unrelated (plugging-in puzzles, prototypes) |
| itch.io HTML5 + "rope-physics" | https://itch.io/games/html5/tag-rope-physics | **3 results** | unrelated (platformers, a rope-engine demo) |
| itch.io HTML5 + "offroad" | https://itch.io/games/html5/tag-offroad | **29 results** | off-road driving/cargo games; none about recovery |
| itch.io HTML5 + "recovery" | https://itch.io/games/html5/tag-recovery | **18 results** | personal-recovery interactive fiction, not vehicles |
| itch.io HTML5 + "salvage" | https://itch.io/games/html5/tag-salvage | **15 results** | space / boat / yard salvage games |
| itch.io search "snatch block" | https://itch.io/search?q=snatch+block | "262 projects match" (fuzzy) | 55 game links on page 1, **none titled "Snatch Block"** |
| Poki Truck hub | https://poki.com/en/truck | 30 truck-game links on page | no winch / crane / salvage / recovery title |
| CrazyGames Truck tag | https://www.crazygames.com/t/truck | 36 games in total (`gamesCount`); first page shows top 15 + top-mobile 10 | first-page titles are driving / parking / cargo only (see Task 1e); pages 2–3 (`/t/truck/2`, `/t/truck/3`) return HTTP 200 but contain **no game links or payload** (client-rendered) — not inspectable |
| Steam search "winch" | `api/storesearch` | 4 results | WINCH IT OUT (+Demo), **Hold My Winch!**, Browning & Winchester Pack (DLC) |
| Steam search "tow truck" | `api/storesearch` | 7 results | Tow Truck; Auto Tow Truck Simulator; SPACE TOW TRUCK (+Demo); Truck Town; Town By Truck; Universal Truck Simulator Tow Games |
| Steam search "crane" | `api/storesearch` | 10 results | Midnight Crane; Super Crane Bug; Crane Logistics Simulator; Super Crane HD; The Little Crane That Could; etc. |
| Steam search "rope physics" / "car towing" | `api/storesearch` | 0 / 0 | — |

Retrieved: 2026-12-05. PRIMARY (each page fetched today).

### 4.4 FALSE LEAD — do not treat as a real product

One WebSearch result (for the query containing "snatch block") produced a summary asserting a free browser game **"Snatch Block" by "Yager"** at `https://yager.de/snatch-block/`, described as an off-road recovery puzzle with anchors and pulleys. The summary itself said this was from the assistant's "knowledge of the one likely match", and the result list contained **no links**. Verification today: `https://yager.de/snatch-block/` → **HTTP 404**; itch.io search for "snatch block" → no such title. **This "game" could not be verified and appears to be a search-tool fabrication.** It is recorded here only so that it is not mistaken for a real competitor. (Note the real similar-named product is Working Load: Tactical Dispatch, above.)

### 4.5 Task 4 — final ranked list (up to 8, 2024–2026), closest first

| # | Game | Year | Platform / URL | One-line description | Closeness to "anchors/pulleys + winch + drive" |
|---|---|---|---|---|---|
| 1 | Working Load: Tactical Dispatch | 2026 | itch.io (browser, Three.js, top-down) — https://backplane-studios.itch.io/working-load-tactical-dispatch | Overhead heavy-recovery sim: rig lines / 2:1 snatch blocks off trees, guardrails and deadmen, reel winch drums, manage WLL, run a towing company | **Very high on mechanics**; different camera (top-down), in development, unrated |
| 2 | Tidebound Salvage | 2026 | CrazyGames (Godot, 3D) — https://www.crazygames.com/game/tidebound-salvage | Salvage tugboat: fire / reel in / pay out a tow cable, manage cable tension, recovery contracts, upgrades | **High** on winch feel and business loop; maritime, no rigging |
| 3 | Hold My Winch! | 2027 (unreleased) | Steam — https://store.steampowered.com/app/4116630/ | Co-op survival: drive an off-roader with front/rear winches, recover the car, reach and repair an antenna | **High** on drive + winch recovery; no placeable rigging mentioned; not out |
| 4 | Offroad Delivery | 2026 | CrazyGames (HTML5, 3D) — https://www.crazygames.com/game/offroad-delivery-uqn | Mud/ford cargo delivery in a pickup; winch to a tree ahead and an auto tow-truck reset when stuck | **Medium** — land truck + winch, but one-key self-recovery |
| 5 | Winch It! | n/d | browser, own site — https://planet221b.com/games/winch-it/ | Casual "cable-pulling physics": operate winches, hook cables to objects, pull them through obstacles, jobs and upgrades | **Medium** — winch/cable is the core verb; no driving or rescue |
| 6 | Ridgebound | 2026 | CrazyGames (HTML5, 3D) — https://www.crazygames.com/game/ridgebound | Open-world off-road exploration; low-range gears and a winch you attach to trees/rocks when stuck | **Medium-low** — self-recovery winch in a collectathon |
| 7 | Winching Simulator | n/d (jam) | browser, own site — https://tristedw.ca/winching-simulator/ | "Physics based off road recovery game built solo in 12 hours for a game jam with Unity" | **High on theme**, trivial depth |
| 8 | WINCH IT OUT | 2024 | Steam (2D) — https://store.steampowered.com/app/2956360/ | Hardcore physics 2D driving platformer; winch is one of several car abilities | **Low-medium** — 2D, ability not simulation |

(n/d = no date shown on the page.)

Take-aways (facts only):
- No game was found that combines **3D third-person driving + player-placed anchors and pulleys + simulated winch cable + rescuing other vehicles**. The nearest mechanic match (Working Load) is top-down; the nearest presentation matches (Tidebound Salvage, Offroad Delivery, Ridgebound) have no rigging.
- The niche is thin on every portal: 0 itch.io HTML5 games tagged "winch", 2 tagged "towing", and none of the Truck-tag games shown on the first page of the CrazyGames Truck listing (top 15 + top-mobile 10, about 20 unique titles) is a recovery game. (Caveat: the Truck tag has 36 games in total; its pages 2–3 are client-rendered with **zero** game links in the server HTML, so the remaining titles could not be inspected. Tow N Go — a tow-themed arcade game — is tagged Truck and is *not* on page 1, which shows that page 1 is not the whole tag.)
- The idea is visibly "in the air": three independent 2026 titles (Working Load, Tidebound Salvage, Offroad Delivery) plus one announced 2027 Steam game (Hold My Winch!) each attack a slice of it.

---

## Task 5 — Name check: "Rescue Works" / "RescueWorks" / "Rescue Works: Build, Drive & Recover"

All checks performed 2026-12-05.

### 5.1 Game stores and portals

| Source | Query / URL | Result | Source type |
|---|---|---|---|
| Steam — search page | https://store.steampowered.com/search/?term=rescue+works (HTTP 200) | 50 results on page 1; **none titled "Rescue Works" or "RescueWorks"**. Nearest by wording: "Rescue Wars", "Rescue Party: Live!", "Rescue Dash - Management Puzzle", "Rescue Team 6", "Wildlife Rescue Simulator", "Ship Simulator: Maritime Search and Rescue", "I Need to Fix My Dream Car (But I Work at a Junkyard)" | PRIMARY |
| Steam — store search API | `api/storesearch` term "rescue works" | total **2**: "DreamWorks Trolls Remix Rescue" ($12.49) and "DreamWorks Trolls Remix Rescue Deluxe Character Pack" ($7.49) — fuzzy matches on the word "works", unrelated | PRIMARY |
| Steam — store search API | "rescueworks" | total **0** | PRIMARY |
| Steam — store search API | "rescue works build drive recover"; "build drive recover" | total **0** / **0** | PRIMARY |
| itch.io — search | https://itch.io/search?q=rescue+works (HTTP 200) | page 1 lists ~40 fuzzy matches (e.g. "Workshop Workers: Fire Rescue & Construction … Godot Kit", "K-Racers: Rescue Run", "Rescue Mission"); **no result titled "Rescue Works" / "RescueWorks"** (string not present in results) | PRIMARY |
| CrazyGames | https://www.crazygames.com/game/rescue-works ; /game/rescueworks | **HTTP 404** both (site search is client-rendered; only slug probes possible) | PRIMARY |
| Poki | https://poki.com/en/g/rescue-works | **HTTP 404** | PRIMARY |
| Apple App Store (US) — iTunes Search API | `itunes.apple.com/search?term=rescue works&entity=software&country=us` | **41 results, none named "Rescue Works"/"RescueWorks"**. Nearest names: "Rescue World!" (Quantum Design Group), "Rescue Machine!" (Geisha Tokyo), "Rescue Run Offroad Snow Heroes", "Rescue Wings!" | PRIMARY |
| Apple App Store (US) — iTunes Search API | term "rescueworks" | **40 results, none with that name** | PRIMARY |
| Google Play (US) | https://play.google.com/store/search?q=rescue%20works&c=apps (HTTP 200) | **27 app results, none named "Rescue Works"/"RescueWorks"** (the string "rescue works" appears only as the query in the page title). Nearest: "Little Rescue Worlds" (com.ocneo.rescueworlds), "Rescue Crew: Strategy Puzzle", "Machine Rescue: Save Lives" | PRIMARY |

### 5.2 Web search

- WebSearch `"Rescue Works" game` → summary: "There doesn't appear to be a game specifically called 'Rescue Works.'" No result links returned. SECONDARY.
- WebSearch `"Build, Drive & Recover" OR "Build Drive Recover" game` → summary: "No results … as a game title." SECONDARY.
- WebSearch `"RescueWorks" OR "Rescue Works" company OR trademark OR software` → the dominant real-world use is the **International Rescue Committee's "RescueWorks" programme**; also small non-profits. SECONDARY lead, then verified:

### 5.3 Potentially conflicting / adjacent uses (verified)

**(a) RescueWorks — International Rescue Committee (humanitarian programme). NOT a game.**
- URL: https://www.rescue.org/topic/rescueworks — HTTP 200. Retrieved: 2026-12-05. PRIMARY.
- `<title>`: "RescueWorks | International Rescue Committee". Meta description (verbatim): "From Syria to Sacramento, RescueWorks invests in people and communities to enhance the skills, income and financial capabilities of the world's most vulnerable populations."
- What it is: an economic-inclusion / livelihoods programme of a large humanitarian NGO. Different field (charitable/economic services) from video games. Whether it holds a registered mark was not checked (see 5.5). Risk to a game title: likely low on goods/services overlap, but the one-word form "RescueWorks" is strongly associated with this organisation in web search.

**(b) Other "Rescueworks" non-profits — SECONDARY only, not verified today.** A search snippet listed "Rescueworks (Rancho Cucamonga, CA)", a non-profit with a GuideStar profile (EIN 82-0673767), and a small LA organisation using the domain rescuworksla.org. Not fetched.

**(c) Name- and concept-adjacent game: "Stormworks: Build and Rescue".** Not a name conflict, but the closest well-known title in naming pattern ("…works: Build and Rescue") and theme (build vehicles, physics, rescue missions).
- URL: https://store.steampowered.com/app/573090/?cc=us — HTTP 200. Retrieved: 2026-12-05. PRIMARY.
- Developer / Publisher: **Geometa**. Release date (as shown): **Sep 17, 2020**. Price **$24.99 USD**. Review summary as shown: "**English Reviews: Very Positive (42,345)** - 90% of the 42,345 user reviews for this game are positive." **Demo: NO** demo button. Platforms: Windows, macOS. Tags (20): Sandbox, Building, Open World, Base Building, Physics, Immersive Sim, Flight, Automation, Programming, Sailing, Exploration, PvP, Naval, Trains, Survival, Tutorial, First-Person, Open World Survival Craft, Third Person, Multiplayer.
- Page text (verbatim): "Join a world where you design, create and pilot your own air sea rescue service. Stormworks: Build and Rescue is a rich and dramatic physics playground. Take your custom-designed, block-based and programmable vehicles into fierce oceanic storms. Plan and execute thrilling rescues in a variety of challenging crisis scenarios."
- DLC visible in store search (PRIMARY, USD): Stormworks: Space $9.99; Stormworks: Search and Destroy $9.99; Stormworks: Industrial Frontier $9.99.

### 5.4 Name-check conclusion

- **No existing game, app or product named "Rescue Works", "RescueWorks" or "Rescue Works: Build, Drive & Recover" was found** on Steam (search page + API), itch.io, CrazyGames (slug probe), Poki (slug probe), the US Apple App Store (API) or Google Play (US), nor in web search.
- The one-word form "RescueWorks" is in active use by the International Rescue Committee for a non-gaming programme (verified).
- "Stormworks: Build and Rescue" is an established game with a similar naming pattern and theme (verified) — consider how "Rescue Works: Build, Drive & Recover" reads next to it.

### 5.5 Trademark databases — NOT CHECKED

- **USPTO** (https://tmsearch.uspto.gov/) — page loads (HTTP 200, `<title>` "Trademark search") but is an Angular single-page app; the server HTML contains no results (16 characters of visible text). Direct API attempts (`POST https://tmsearch.uspto.gov/api-v1-0-0/tmsearch`) returned **HTTP 405 MethodNotAllowed**. **Recorded as: not checked (requires interactive session).**
- **WIPO Global Brand Database** (https://branddb.wipo.int/en) — HTTP 200 but a 1,699-byte empty JS shell with no title or text. **Recorded as: not checked (requires interactive session).**
- Therefore **no statement can be made about whether "Rescue Works" / "RescueWorks" is a registered or applied-for trademark in any class.** This must be checked manually by a person (and/or by a lawyer) before the name is committed.

---

## Task 6 — Steam pricing reference (to inform a US$9.99–14.99 hypothesis)

All prices are the **USD list price shown to a US, anonymous session on 2026-12-05** (`?cc=us`). "Demo" = a "Download Demo" button on the store page (`demoGameBtn`). All rows are PRIMARY (store page fetched today).

### 6.1 The four reference titles

| Title | App ID | Release | List price (USD) | Sale at retrieval | Review summary as shown | Demo |
|---|---|---|---|---|---|---|
| RoadCraft | 2104890 | May 20, 2025 | **$39.99** | none on base game | Mostly Positive (7,047 English) — 71%; recent 75% of 305 | **YES** — "RoadCraft Demo" (3456580) |
| SnowRunner | 1465360 | May 17, 2021 | **$29.99** | none on base game | Very Positive (19,833 English) — 89%; recent 94% of 1,067 | no |
| Teardown | 1167630 | Apr 21, 2022 | **$29.99** | none | Overwhelmingly Positive (77,478 English) — 95%; recent 96% of 1,340 | no |
| Poly Bridge 3 | 1850160 | May 30, 2023 | **$19.99** | none | Overwhelmingly Positive (1,515 English) — 96%; recent 90% of 32 | no |

### 6.2 Comparable indie physics / simulation titles (crane, cable, construction, heavy-equipment or rigging mechanics), released 2023–2026

| Title | App ID | Developer | Release | Price (USD) | Review summary as shown | Demo | Relevance |
|---|---|---|---|---|---|---|---|
| **The Enjenir: The Engineering Physics Building Simulator** | 1800940 | PeatyTurf | Dec 18, 2023 | **$14.99** | All Reviews: Very Positive (697) — 91% | **YES** — "The Enjenir Demo" (2084640) | "100% physics driven building system", gridless 3D sandbox building, third-person ragdoll. Tags: Sandbox, Physics, Parkour, Medieval, Base Building, Funny, Third Person, Simulation, Building |
| **GearBlocks** | 1305080 | SmashHammer Games | Nov 9, 2023 | **$14.99** | All Reviews: Very Positive (785) — 90%; recent 100% of 15 | no | "Build all things mechanical: cars, trucks, cranes, tanks, gearboxes, engines … Test your creations to destruction". Tags: Building, Physics, Simulation, Sandbox, Moddable, Destruction, Automobile Sim, Driving |
| **Groundwork Simulator** | 5306540 | XYZ STUDIO | Oct 22, 2026 | **$17.49 on sale (30% off; list $24.99)** | All Reviews: Mostly Positive (1,402) — 79%; recent 88% of 438 | no | Open-world heavy-machinery sim (excavators, wheel loaders, bulldozers), co-op. Tags: Simulation, Sandbox, Job Simulator, Mining, Physics, Building, Co-op, Open World, Driving, Multiplayer |
| **MineMogul** | 3846120 | NoodleForge (Gvarados & Diomonder) | Dec 4, 2025 | **$11.99 on sale (20% off; list $14.99)** | English Reviews: Overwhelmingly Positive (3,552) — 96%; recent 99% of 334 | **YES** — "MineMogul Demo" (3846220) | "physics-based automation sandbox"; Early Access tag. Shows what a 96%-rated indie physics sim with a demo prices at. |
| **Nuclear Design Bureau** | 4190240 | Design Bureau KB-11 | Sep 14, 2026 | **$9.99** | All Reviews: Very Positive (535) — 80%; recent 87% of 96 | no | "A hardcore physics game" (2D engineering design; page carries an Early Access warning). A $9.99 data point for a niche engineering sim. |
| **Offroad Frontiers** | 4584440 | Nentori Software LLC | May 16, 2026 | **$14.99** | "3 user reviews — Need more user reviews to generate a score" | no | Off-road driving with "realistic vehicle physics". A $14.99 data point for a small off-road indie. |
| KILLDOZER SIMULATOR | 2849750 | wildgoose | Dec 1, 2026 | $8.99 on sale (10% off; list $9.99) | Overwhelmingly Positive (510) — 98% | YES (5421980) | Top-down destruction roguelite — not a sim; included only as a price point for a "machine" indie hit |
| Offroad Delivery Service | 1521250 | Games Operators | "To be announced" | none yet | No user reviews | no | Unreleased off-road courier sim |
| **OFFROAD Recovery: Yoho Trails** | 4792680 | GHOAT LABORATORIES Inc. | "Coming soon" | none yet | No user reviews | no | **Unreleased, directly in-genre**: "Recover stranded vehicles, clear routes, and keep remote access open in a terrain‑first off‑road recovery sim". Tags: Simulation, Offroad, Adventure, Driving, Physics, Automobile Sim, Singleplayer, Exploration, Indie, Immersive Sim |
| Hold My Winch! | 4116630 | IMarin Labs | 2027 | none yet | No user reviews | no | Unreleased co-op driving + winch recovery (see Task 4) |

Context (outside the 2023–2026 window but concept-close): **Stormworks: Build and Rescue** (573090, Geometa, Sep 17 2020) — **$24.99**, Very Positive (42,345 English) 90%, no demo. **SPACE TOW TRUCK** (1273600, 2021) — $9.99, Positive (15), demo yes.

### 6.3 Other price points seen in Steam search results today (listing rows, not individually page-verified)

From Steam search pages (PRIMARY listing data: release date, price and review tooltip as shown in the results row):
- "VE GSIM Tower Crane Simulator" $24.99; "VE GSIM Crane Simulator" $9.99; "Crane Truck Simulator VR" $3.99 (Dec 31, 2024); "Super Crane Bug" $7.99 (Mar 10, 2023, Positive 86% of 15); "Tale of Two Cranes" $8.99 (Mar 7, 2024, Mixed 59% of 22); "The Little Crane That Could" $11.99.
- "Bridge! 3" $12.99; "Poly Bridge" (first game) $9.99; "Bridge Builder Racer" $3.99.
- "Coldwater County" $4.99 (Nov 12, 2026); "DiggerSim - Excavator Simulator" $4.99.
- "Dumb Ways to Build" $7.99 list (Sep 10, 2026, Very Positive 90% of 666); "Forest Construction VR" $14.99 (Mar 11, 2026).
- "Tow Truck" $39.99 (May 10, 2024; 9 reviews — page-verified, see Task 4); "Auto Tow Truck Simulator" $4.99 list (Dec 13, 2023; 7 reviews — page-verified).

### 6.4 What the numbers say about a US$9.99–14.99 hypothesis (facts, then a restrained reading)

Facts:
- The four reference titles are all priced **above** the hypothesis band: $19.99 (Poly Bridge 3), $29.99 (SnowRunner, Teardown), $39.99 (RoadCraft). They are not like-for-like: two are Saber/Focus AAA-sim products, Teardown is an established hit, Poly Bridge 3 is the third entry of a genre-defining series.
- The closest like-for-like indie physics / engineering sandboxes released 2023–2026 that have real review volume are priced **at the top of, or just above, the band**: The Enjenir $14.99 (697 reviews, 91%), GearBlocks $14.99 (785 reviews, 90%), Groundwork Simulator $24.99 list (1,402 reviews, 79%), MineMogul $14.99 list (3,552 English reviews, 96%), Nuclear Design Bureau $9.99 (535 reviews, 80%).
- Two of the five are currently on sale (Groundwork −30%, MineMogul −20%), so the observed transaction prices today were $17.49 and $11.99.
- **Demos:** present for 2 of the 5 comparables (The Enjenir, MineMogul) and for the most expensive reference title (RoadCraft). None of SnowRunner / Teardown / Poly Bridge 3 has one. Among tiny/low-review titles, demos exist for WINCH IT OUT and SPACE TOW TRUCK.
- Low-priced entries in the "tow/crane" space ($0.99–$7.99) mostly have very few reviews (≤15) or low scores; the only such title with a strong score is WINCH IT OUT ("Positive (13)").

Reading (clearly an inference, not a measured fact): a $9.99–14.99 list price sits in the same band as successful indie physics-engineering sandboxes with several hundred to several thousand reviews. The data does not show what an *untested new IP* in this niche would sell, nor revenue, wishlists, or conversion; it only shows list prices and review counts.

---

## Not verified / could not access

**Not accessed (blocked, not retrievable, or not attempted)**
1. **CrazyGames site search** — client-rendered; could not be queried. Discovery on CrazyGames relied on web search + direct slug probes + tag/category first pages. A game on CrazyGames with an un-guessed slug would have been missed.
2. **CrazyGames internal JSON API** — not attempted (known to reject direct calls). All CrazyGames data came from server-rendered HTML payloads.
3. **CrazyGames listing pages 2+** — e.g. https://www.crazygames.com/t/truck/2 and /3 return HTTP 200 but contain **no game links or payload** (client-rendered). Only first pages (top 15 + top-mobile 10, or the 15-item hot list) were visible. "No X in the Truck tag" statements therefore cover page 1 only.
4. **CrazyGames rating / review text** — CrazyGames exposes no written reviews; only a 10-point rating with upvote/downvote counts on game pages. No qualitative user feedback could be read for any CrazyGames title.
5. **Steam all-language review totals** — not retrieved. The anonymous store page headlines the English-language summary only; the JSON endpoint `https://store.steampowered.com/appreviews/<id>?json=1` answered **HTTP 302 → store front** from this network for all four titles.
6. **Steam review pain points** — based on a **9-card sample** of the first page of "top rated" negative English reviews per title (steamcommunity.com). Not weighted, not exhaustive, not a statistical measure. The helpful-count for each quote is given so the reader can judge weight.
7. **Trademark registers — NOT CHECKED.** USPTO (https://tmsearch.uspto.gov/) is an Angular app with no server-rendered results; direct API calls returned HTTP 405. WIPO Global Brand Database (https://branddb.wipo.int/en) returned an empty JS shell. Both: "not checked (requires interactive session)". **Trademark availability of "Rescue Works"/"RescueWorks" is unknown.**
8. **Poki** — the search URL pattern (`/en/search?q=…`) returns HTTP 404; only the Truck hub page and two slug probes (`/en/g/rescue-works`, plus five guessed game slugs) were checked. Poki's catalogue was **not** searched exhaustively; absence of Tidebound Salvage / Offroad Delivery / Ridgebound on Poki is based on failed slug guesses only.
9. **Name check coverage gaps** — Epic Games Store, Roblox, Xbox, PlayStation, Nintendo eShop, Amazon Appstore, non-US App Store / Play Store locales, domain registries and social handles were **not** checked. Apple / Google checks covered the US store's first page of results only (41 / 40 and 27 apps).
10. **itch.io** — only the first page of search results and eight HTML5 tag pages were read; tag counts are itch.io's own result counts for the "HTML5" platform filter and may omit games tagged for downloadable builds only.

**Secondary / unverified claims mentioned above (not to be used as facts)**
- "Snatch Block by Yager" — a search-tool fabrication; URL 404 (see 4.4).
- WebGameDB concurrency figures for Mechacraft.io ("~132 online") — search snippet only.
- RoadCraft "Next Fest demo", PlayStation/Xbox versions, and a third-party revenue estimate ("Markan") — search snippets only; the revenue figure is deliberately not recorded.
- A search snippet's "8.9/10 (~9,176 ratings)" for Build & Drive — differs from today's page value (8.8, 10,688 votes); page value used.
- "Rescueworks (Rancho Cucamonga, CA)" non-profit and the LA organisation — search snippets only, not fetched.
- MiniPlay's "12,047 Plays / 4.8 (139 votes)" for Mechacraft.io is that portal's own counter (page fetched, but the number is MiniPlay's, not the developer's).

**Methodological caveats on numbers that WERE retrieved**
- CrazyGames `totalPlays` / `totalLikes` are **lifetime cumulative** counts; `likes` on listings = `upvotes` (not net of downvotes). They say nothing about current traffic, retention, session length or revenue.
- CrazyGames `addedOn` is the date the game was added to CrazyGames, **not** the game's original release date.
- CrazyGames "releaseYear" on listings is the platform's own field; e.g. Tow N Go shows 2023 (WebGL) although its page says July 2022 on mobile.
- CrazyGames pages were fetched from a US data-centre location (the page's own script reported `countryCode: US`); merchandising may differ by region, and the /hot list reflects a single moment on 2026-12-05.
- Steam prices are USD list prices for an anonymous US session on 2026-12-05; regional prices, VAT and bundle pricing were not examined. Live review counts moved by a few units between the search page and the store page within minutes (e.g. KILLDOZER SIMULATOR 507 → 510), so all counts are approximate to the moment of fetching.
- "Votes" in Task 2 is upvotes + downvotes, computed here.
- **No game was played and no trailer was watched.** Every gameplay description is from store/listing text. "Presentation" statements (2D / 3D / top-down) come from platform tags and engine labels, not from viewing the games; **visual quality was not assessed at all**.
- Nothing about revenue, sales, wishlists, conversion or player counts for any title was retrieved.

---

*End of raw findings. File: `~/Downloads/zcode数据/Rescue Works/docs/research/market_raw.md`. All retrievals 2026-12-05.*
