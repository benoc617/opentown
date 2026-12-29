# TODO

Ideas parked for later, roughly in the order they came up.

1. More vehicle models still (each is one entry in `VehicleSpecs` plus a model).
2. Water, further: fishing from a boat, swimming.
3. Interiors for the remaining town buildings (one per block can be entered; the rest are solid with
   painted-on windows), and something to do on the upper floors.
4. Friends: let a home's owner allow other players through their locked doors.
5. More to buy for the home, and a use for the TV (the couch can be sat on; the TV is decoration so far).
6. More jobs still (taxi, parcel and pizza rounds, and three counter shifts exist), and sizes of fish (there are six kinds).
7. A richer inventory screen, with pictures of the items; it is a list for now.
8. Missions with a story, further: the notice board has six and the Chief two (the spy heist). Still wanted: characters with something to say, chains with choices, co-op missions, a guard or alarm in the museum, a maze that changes, and the diamond vanishing from its case once taken.
9. More toys (a foam bat, zapper and water balloons exist); show bolts and balloons to joined players.
10. Planes.
11. iPad on a real device (needs a bundle ID and signing; it runs in the simulator), Apple TV and Windows builds.
12. Online play over the internet: the game joins world servers (Game Center, device tokens, pinned TLS), runs them from its menu, and wakes ones that sleep while empty. Still needed: a Linux build of the game for the server image; a first real deployment (always-on or on-demand) and its cold-start time; a real Game Center sign-in on a signed build; a map hash on joining; more players than homes.
13. Music, and more sounds (horns, ambience, voices). Effects are synthesised in `Sound.cs`.
14. Real art in place of the block models.
15. A day and night cycle, and a clock.
16. Old Town, further: something to do in the halls (they hold exhibits and benches), and interiors for the round, triangular and L-shaped buildings.

17. Characters, further: face shapes; more hairstyles; naming saved outfits.
18. A data-driven town and an OpenStreetMap import: Central Square and The Port as far as Broadway are in, with a subway. Next: Hampshire Street and the blocks beyond; bridges for Western Avenue and River Street; the remaining one-way streets; narrow shop interiors; a venue job; a train to see and ride; textured walls for the towers and homes; the same data model for the rest of the town. See `docs/cambridge-plan.md` and `docs/world-model.md`.
19. Saves that sync between devices (iCloud, Steam Cloud). They are local files for now.

## Done

- A toy shop with a foam bat, a zapper and water balloons.
- A taxi service, parcel and pizza delivery rounds, a post office, and six kinds of fish.
- A taxi, SUV, limousine, quad bike, go-kart and jet ski; footpaths round Old Town's plaza.
- Bridges raised on approaches so boats pass underneath.
- A relay for play across networks, steadier motion for joined players, other players' fishing floats, and a version check on joining.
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
