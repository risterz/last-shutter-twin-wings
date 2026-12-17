# Service decks and Selera

The three slab materials use original, seeded finishes. From the project directory, run
`python ArtSources/Wings/flats.py` with NumPy, SciPy and Pillow to regenerate all twelve
albedo, normal, microfinish and patina maps. The authoring coordinates assume the
current food-court furniture, B1 storage and plant-room layout.

High adds moulded tread blocks and service hardware to the parked forklift, true
wire guard cages and latches to both condenser banks, and a close-range meal
with sambal, cucumber slices and a printed receipt. These props are emitted by
the existing surface batches in the matching wing scripts. Low keeps the
maps and the original lighter silhouette meshes. Neither uses new triggers.

The close-up receiving hall pass also adds stamped label sets, carton edge
protectors, strapping, punched rack supports, a spoke-and-rim truck wheel
and hardware on the street doors. The terminal artwork, plant equipment
and food sets stay in each wing's own source file, next to the original
fixtures they dress. The new detail follows the same scene lifetime as the
base scene; it isn't spawned one prop at a time during play.
