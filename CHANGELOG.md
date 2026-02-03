# Lethal Company Hide n Seek 1.3.0
- Compatibility with V73.
- Some code cleanup and optimizations
- Added the ability for seekers to disguise themselves as scrap items. This can be toggled on/off in the configuration.
- Compatibility with More Company cosmetics, they now hide when you disguise. Note: More Company does NOT need to be installed, the mod works without it as well.
- Updated HUD to show disguise status. This includes some resizing of the panel.
- Changed the default configuration file name and location to use the plugin location.

# Lethal Company Hide n Seek 1.2.0
- Added the ability for shotguns to be able to break doors. Hits can be configured in the config.
- Added the ability to lock doors using keys.
- Replaced teleport mine models with a custom one, including a customized tooltip and better identification.
- Added an experimental Stat tracker (disabled by default as of now) which tracks fun achievements during gameplay.
- Reworked how configurations work. The host now shares its own configuration with clients meaning improved synchronisation, enhancing future developments.
- Added the shovel as a new weapon for the seeker.
- Added the ability to choose which weapons the seeker can get at the start of the game.
- Added a sort of gamemode setting, where the seeker can get only a shovel until 12AM, then gets the shotgun as well.

# Lethal Company Hide n Seek 1.1.0
- Reworked seeker choosing. New logic is chance based and is aimed at making the gameplay more fair for everyone.

> This new method has not been tested thoroughly, if issues are encountered the system can be reverted to the old one in the configuration.
- Added teleport mine spawning in the facility. (Can be turned off via the config)
> These mines do not explode and don't harm the player, instead after a few seconds the closest player gets teleported to a random inside location.

- Potential fix for an edge case where the ship lever can be softlocked requiring a lobby restart.
- Round number now correctly resets to 1 when leaving the lobby.
- Every suit is now unlocked in the ship by default.
- Added an option to enable custom default suit for both the seeker and hiders.
- Added a config setting where the default seeker and hider suit can be selected.
- Prevented the seeker from switching the cameras in the ship.
- Initial interaction code for keys to be able to lock doors, and for shotguns to be able to break doors added.
> Release of this feature is intended for a later version.
- The ship now early leaves after roughly 3.5 hours instead of a bit more than 1.
- Download size is drastically reduced.


# Lethal Company Hide n Seek 1.0.1
- Fixed a critical issue involving player death.

# Lethal Company Hide n Seek 1.0.0
Initial release.
 
 **Features:**
 - Random seeker choosing
 - Automatic game flow
 - Shotgun distribution to the seeker
 - Round tracking
 - Gameplay configuration