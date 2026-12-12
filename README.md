# CCT382 Milestone Assignment Prototype
This project is a simple Unity game designed as an introduction into creating Unity games. Structurally this project is very simplistic, using Unity systems in order to create a functional game prototype. The game is structured into 3 main rooms. These rooms all display elements of gameplay designed to be simple to understand.
## Room 1 
The start room where the character begins the game. In this room there is nothing except for a quick drop with a hallway for the player to follow. Falling down the drop incentivizes the player to follow down the hallway. This will lead them into the Room 2. 
![](https://github.com/wunguss12/cct382_milestone1_character/blob/main/room1.gif)
## Room 2
Room 2 is where the most amount of gameplay elements reside. In this room the player encounters 4 things. 
1. A patrolling guard walking around the room. This guard has a vision cone that is there for the user to visually see where they can step without getting caught. The player can attack the guard in order to defeat it before it hits you enough times to reduce your health to 0.
2. 3 block barriers that are there to block the guards line of sight in order to allow a stealth approach to the game.
3. A moving door that requires the player to reach quickly before it closes. If the door is reached before its closed, the player can follow a hallway to reach Room 3. This encourages a faster playstyle to the level.
4. An open door that leads to a hallway with a jump. If you fail the jump you take enough damage to lose the level. If you succeed the jump you get to reach the win zone.

![](https://github.com/wunguss12/cct382_milestone1_character/blob/main/room2attack.gif)

## Room 3
The final room that contains 1 object, a Gold Sphere that glows. Win the player's character runs into the sphere, the player loses control of the character and is prompted with a "You Win!" card.
![](https://github.com/wunguss12/cct382_milestone1_character/blob/main/room3jump.gif)

![](https://github.com/wunguss12/cct382_milestone1_character/blob/main/room3door.gif)

### Win or Lose
In order to win the game, the player must reach Room 3 and the win zone Gold Sphere. The player can lose the game by getting their health reduced to 0. This can be done by getting hit by the guard or by failing the jump in the hallway into Room 3. 

![](https://github.com/wunguss12/cct382_milestone1_character/blob/main/pitlose.gif)

## Running the build
In order to actually play the prototype game you must first locate the "exe" folder in the repository. You must then download that folder. Once that folder is downloaded, extract the zip and run the exe file within the folder. Open it and play.
