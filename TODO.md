# TODO

Ideas parked for later, roughly in the order they came up.

1. More vehicle models still (each is one entry in `VehicleSpecs` plus a model).
2. Water, further: fishing from a boat, swimming.
3. Interiors for the remaining town buildings (one per block can be entered; the rest are solid with
   painted-on windows), and something to do on the upper floors.
4. Friends: let a home's owner allow other players through their locked doors.
5. More to buy for the home, and a use for the TV (the couch can be sat on; the TV is decoration so far).
6. A richer inventory screen, with pictures of the items; it is a list for now.
7. Missions with a story, further: the notice board has fourteen and the Chief two (the spy heist). None has been played through by hand since the last eight were added: time limits and rewards want tuning. Still wanted: characters with something to say, chains with choices, co-op missions, a guard or alarm in the museum, a maze that changes, and the diamond vanishing from its case once taken.
8. More toys (a foam bat, zapper and water balloons exist); show bolts and balloons to joined players (a mission's fires are shown already).
9. Planes.
10. Apple TV and Windows builds. (iPad runs on real devices.)
11. Online play over the internet works: world servers with Game Center, a waiting room, in-game management, short links and sleeping when empty, deployed once on AWS. Still to do: try the waiting room, "Invite a friend" and tapped links on devices; a signed Mac build with Game Center; a map hash on joining; more players than homes; confirming the budget sees a woken world's cost once its task carries the project's tag (a $25 monthly budget on the tag exists); the alarms of the runbook's section 4; reading a day of the wake function's request log to see what still gets past the edge filter.
12. Music, and more sounds (horns, ambience, voices). Effects are synthesised in `Sound.cs`.
13. Art, further. Lighting, surfaces, vehicles, planting, street furniture, people's faces and two landmarks are authored now (`docs/graphics.md`). Still plain: the walls of ordinary buildings (flat, with painted windows), interiors, and people, who are jointed parts and not skin. More landmarks, each from photographs of all four sides.
14. A day and night cycle, and a clock.
15. Old Town, further: something to do in the halls (they hold exhibits and benches), and interiors for the round, triangular and L-shaped buildings.

16. Characters, further: face shapes; more hairstyles; naming saved outfits.
17. A data-driven town and an OpenStreetMap import: Central Square and The Port as far as Broadway are in, with a subway. Next: Hampshire Street and the blocks beyond; the remaining one-way streets; narrow shop interiors; a venue job; a train to see and ride; textured walls for the towers and homes; the same data model for the rest of the town. See `docs/cambridge-plan.md` and `docs/world-model.md`.
18. Saves that sync between devices (iCloud, Steam Cloud). They are local files for now.
19. Predict a joined player's own vehicle on their device. Steering goes to the server and back before it is seen, so driving over the internet lags a little behind the controls.
20. See-through water again. It was made opaque while chasing magenta water on the iPads; the real cause was a join destroying the new town's water materials, since fixed, so the rippled see-through material can come back once it has been seen to draw on an iPad.
21. Tests that fail now and then on a busy machine, starting with the helicopter bail-out at four times speed. Split screen has not been looked at since the graphics upgrade.
22. Play-test on devices what has only been tested by machine: the steering's feel, the map's pinch and taps from a joined device, the garage setting a vehicle square, the new footstep, and memory holding steady across joins.
23. A fishing minigame with more to it. Landing a fish is one press on the bite for now. Wanted: reeling it in, by circling a finger on a touchscreen as if winding the reel, tapping a key over and over on a keyboard, and circling either stick on a controller; harder for the prize fish.

## Done

- A graphics upgrade: sun, sky and shadows, authored walls, roads and water, modelled vehicles, trees, street furniture, people with faces, City Hall and the fire station as themselves, and a quality switch.
- Lamps, hydrants and bins that stop you, and kerbs to bump over.
- A bar across the top with health, cash, and buttons for the backpack, map and menu; tidier touch buttons.
- A map marker for each vehicle you own and have left somewhere; a map that stays open, zooms and slides by touch, and takes a tap where it was made on a joined device.
- Twice the traffic, and steering that is calmer at every speed; a garage that sets a vehicle square when its door closes.
- Eight more notice-board missions, all open once the tutorial is done; a taxi fare that falls with each crash.
- Fixes found by playing in a world: vehicles shaking, sidewalks flickering, water turning magenta after a join, and memory growing with every town built.
- The world server: answers junk requests at the edge of the network, logs each request to its wake function, and takes more wake calls at once.
- A script that runs the tests in several editors at once, and a build stamp on the About page.
- A toy shop with a foam bat, a zapper and water balloons.
- A taxi service, parcel and pizza delivery rounds, a post office, and six kinds of fish.
- A taxi, SUV, limousine, quad bike, go-kart and jet ski; footpaths round Old Town's plaza.
- Bridges raised on approaches so boats pass underneath.
- Steadier motion for joined players, other players' fishing floats, and a version check on joining. (The relay was replaced by world servers.)
- Hairstyles, saved outfits, text entry without a keyboard, and switching character from the game menu.
- Old Town: traffic lights where streets meet the ring road, and five halls to walk into.
- A lake, docks on the sea, river and lake, a rowboat and a speedboat, fishing in the river and lake.
- A scooter, pickup, van and bus.
- Online play on a local network: one device hosts, up to three more join with their own characters.
- Touch controls and an iOS build that runs in the iPad simulator.
- Old Town: a roundabout with a monument at the plaza, four buildings to go inside, and a café to work in.
- A world 60% larger: a river with three bridges and a district on the far bank.
- Sound effects: footsteps, engines and rotors, crashes, explosions, doors, elevators, cash, fishing, menus.
- The inventory as its own dialog; "your" on owned vehicles' prompts.
- Double yellow centre lines on every street.
- A sports car and a sport bike; per-model hit points, speed, acceleration, braking and turning.
- An auto shop that repairs owned vehicles, repaints them, and sells engine, transmission, brake and steering upgrades.
- More detailed vehicles, three kinds of tree, shore palms, a park fountain, and trim, entrances and roof plant on buildings.
- Sitting: benches in the park and by the sea, chairs, the couch; townspeople rest on benches.
- Detailed furniture in homes, shops and offices; price tags over the vehicles for sale.
- Jointed toy figures with walk, ride, climb and tumble poses; townspeople with random looks and outfits.
- A clothes store, a wardrobe in the bedroom and a mirror in the bathroom (also the new-character screen).
- Characters saved automatically, chosen or created on joining, renamed at the mirror, deleted after a warning.
- Elevators with a floor selector, interior floors, stairs and roof doors in one building per block.
- Doors that open as you approach; house and garage doors open only for the home's owner.
- See-through glass windows in homes and enterable buildings.
- A backpack and carrying an item in each hand.
- Fish in the sea, and fishing with a fishing pole in marked areas that run out and restock.
- Jobs: a fish market that buys fish and sells poles, and timed shifts at the diner with impatient customers.
- Homes start bare; a computer upstairs sells a refrigerator, couch, TV and a second garage spot.
- Mouse look, and pointing and clicking on the map.
- Map icons for homes, shops and workplaces.
- Real vehicle prices, from $100 for a bicycle to $10,000 for a helicopter.
- Sidewalks on both sides of every street, with traffic lights and walk signs that townspeople obey.
- An action button for each hand, an inventory screen, and a grocery store sharing the diner's shift job.
- Old Town: a district with a curved ring road, diagonal avenues and buildings that aren't boxes.
- A notice board with five missions that unlock in turn, and one shared instruction box and status line for missions, taxi fares, delivery rounds and counter shifts.
- Central Square, first slice: Mass Ave from City Hall to Norfolk Street imported from OpenStreetMap, with one-way streets, real building outlines and names, and the compass turned to real north. Next steps are in `docs/cambridge-plan.md`.

## Decided against

- A marker in the world for the chosen destination: the map is enough.
- Carjacking, or otherwise taking a vehicle that has a driver.
