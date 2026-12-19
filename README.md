# Dynamic Temperature
Dynamic Temperature (formerly CoolHome by yasenfire) is a gameplay simulation mod for The Long Dark by Hinterland Studio, Inc.

## Simulation

Dynamic Temperature adds a brand new gameplay system to The Long Dark. Managing the internal temperature of your shelter. Gone are the days of magical internal heating in most indoor locations. The rules of thermodynamics are now in play via a complex simulation, and you will need to work hard to keep your shelter warm. By default the temperature indoors will reduce to the current air temperature of the outdoors, and dynamically change as the time of day and weather affect the outdoor environment/temperature. 

Heat is kept in two main places in any building; the air and the mass. 

The air is self explanatory, it's the air taking up the volume of a space. It heats quickly but doesn't hold much heat.
The mass makes up the walls, floor, ceiling and any objects in the space. The inner edge of these surfaces heat slowly, taking energy from the air via conduction in. The outer edge heats even slower and takes energy from the inner part of the wall via conduction and releases that energy to the outdoors.

Heat is always trying to escape, and in the cold is relentless.

## Heating & Cooling

In order to stay warm indoors, you will need to maintain a consistent heat source to warm the air and the mass.

Fire is the most optimal way to keep an interior warm. Maintain a lit fire and you will begin to warm your shelter. The warmer the fire, the faster it heats up the 
Flares and torches also contribute a small amount of warmth, as does lit lanterns. Candles from the Candlelight mod are also included.
Even the player's breath/body also contributes a small amount of energy to the air.

Over time this heat will raise the internal temperature of the shelter, which will last even once the heat source has gone out.
However without consistent warming, each interior location will lose heat over time, until returning to the lowest energy state, that being the outdoor temperature.

## Thermodynamic Factors

Each shelter has a complex profile with various factors that determine how it warms and cools. These thermodynamic factors determine how the simulation plays.

### Size

The size of a shelter impacts the simulation significantly. A smaller area/volume is much quicker to heat but loses heat quickly too. A larger area takes significantly longer to heat, and extremely large buildings may be nearly impossible to heat at all. They lose any heat much slower comparatively. The size of a building will be the biggest factor in how viable a shelter is.

### Material

The material of a shelter also plays a critical role. Materials like wood and concrete are much better at insulating and storing heat than brick, steel, aluminum or rock. The material also affects the thickness of the walls and surfaces, which play a major role in heat transfer via conduction through the walls and outside. 

### Roof and Floor

The roof and floor of a building also impact the simulation. Raised floors don't make contact with the ground, which means it is another surface exposed to the outside air, making it another surface for heat to escape. Flat slab floors or underground surfaces like bunkers make contact with the solid ground, and only lose heat to it, down to around 0 degrees celsius. 

Different shaped roofs affect the volume of a space, which affects how much air it has and thus how much heat is stored in the air. As well as the shape of the ceiling and walls. Gabled roofs have more area, compared to flat roofs, etc... Roofs with a ceiling and attic below the peak height don't store any heat in them.

### Windows

Windows play a significant role in heat loss in a space as they are the primary method of heat escaping directly from the air. Glass is thin enough that the simulation treats it as a convection medium. The more windows a building has, and the larger they are, the more heat will escape. All windows are treated as single pane.

### Structural Integrity

If a building has any holes, damaged sections of walls or broken windows/doors, heat will escape dramatically. It's borderline impossible to heat these locations effectively. Choose your shelters wisely. 

### Aurora

During the aurora, any electronics including lights, machines, computers, etc... will provide a small amount of energy. The more electronics a space has, the more heat will be contributed during an active aurora. The amount is minimal.

### Heaters

During an active aurora, some buildings will have their heaters turn on. Large industrial buildings, and small residential homes alike. These will provide some notable warmth to a space and can be useful for locations without a place to light a fire. 

## Fire Overhaul Integration

If you are using Fire Overhaul, the mod seamlessly integrates into it. The simulated fires from that mod contribute directly with their output power based on the type of fire it is. It can be harder to warm interiors using this mod, but it is more realistic. 

## Seamless Interiors Integration

The mod is fully integrated with Seamless Interiors. And, when any window is opened, heat escapes through the open area as you'd expect. Pro-tip: don't open windows unless you absolutely have to.

## Settings

The heating and cooling coefficient settings allow you to adjust the overall effect heat sources have on heating interiors and how quickly they cool down and lose heat.

## Installation
* Move **DynamicTemperature.dll** in the downloaded ZIP to the Mods folder. Move **DynamicTemperature** folder to the Mods folder.

## Special Thanks
Yasenfire for the original mod CoolHome
