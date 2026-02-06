# React-UI: Unity Game with React/TypeScript/Vite UI

## Project Purpose

This project is a proof-of-concept demonstrating that a Unity game can use **React, TypeScript, and Vite** for its UI layer instead of Unity's built-in UI systems (uGUI, UI Toolkit). The goal is to prove that modern web frameworks can serve as effective, maintainable, and beautiful UI solutions for Unity games.

## Why React UI for Unity?

- **Modern Development Experience**: Hot module replacement, TypeScript type safety, component-based architecture
- **Rich Ecosystem**: Access to thousands of React UI libraries and components
- **Familiar Tooling**: Web developers can contribute to game UI without learning Unity-specific systems
- **Responsive Design**: CSS-based layouts that adapt to different screen sizes
- **Separation of Concerns**: Game logic in Unity, UI in React - clean boundaries

## Tech Stack

| Layer | Technology | Purpose |
|-------|------------|---------|
| Game Engine | Unity 6 (6000.3.5f2) | Core game logic, physics, rendering |
| Game Scripts | C# | Player movement, collectibles, game state |
| UI Framework | React 18+ | User interface components |
| UI Language | TypeScript | Type-safe UI development |
| Build Tool | Vite | Fast development server and bundling |
| Communication | WebSocket | Real-time Unity ↔ React data sync |

## Architecture

```
┌─────────────────────────────────────────────────────────────┐
│                        Unity Game                           │
│  ┌─────────────┐  ┌─────────────┐  ┌─────────────────────┐ │
│  │   Player    │  │    Coins    │  │    GameManager      │ │
│  │ Controller  │──│  Collector  │──│  (State + Bridge)   │ │
│  └─────────────┘  └─────────────┘  └──────────┬──────────┘ │
└───────────────────────────────────────────────┼─────────────┘
                                                │ WebSocket
┌───────────────────────────────────────────────┼─────────────┐
│                     React UI                  │             │
│  ┌─────────────┐  ┌─────────────┐  ┌─────────▼───────────┐ │
│  │  HUD        │  │  Inventory  │  │   WebSocket Client  │ │
│  │  (Coins)    │◄─│   Panel     │◄─│   (State Sync)      │ │
│  └─────────────┘  └─────────────┘  └─────────────────────┘ │
└─────────────────────────────────────────────────────────────┘
```

## Current Implementation Status

### Implemented
- [x] Player movement and jumping (`PlayerController.cs`)
- [x] Coin collection system (`CoinCollector.cs`, `Coin.cs`)
- [x] Game state management (`GameManager.cs`)
- [x] Editor setup tools for prefabs and scene (`GameSetup.cs`)

### Planned (Future)
- [ ] React UI application (Vite + TypeScript)
- [ ] WebSocket bridge between Unity and React
- [ ] HUD displaying coin count
- [ ] Menu system in React

## Quick Start

### Setting Up the Game in Unity

1. Open the project in Unity 6
2. Wait for scripts to compile (check Console for errors)
3. Go to menu: **React-UI > Setup Game** (or press `Ctrl+Shift+G` / `Cmd+Shift+G`)
4. This will automatically:
   - Create "Coin" tag and "Ground" layer
   - Create Player, Coin, and Ground prefabs
   - Set up the SampleScene with platforms and coins
5. Press Play to test the game!

### Manual Setup (Alternative)

If you prefer manual setup or the auto-setup encounters issues:

1. **Create Tags/Layers**:
   - Add "Coin" tag in Edit > Project Settings > Tags and Layers
   - Add "Ground" layer (for ground detection)

2. **Create Player Prefab**:
   - Create empty GameObject named "Player"
   - Add `SpriteRenderer` with `character_beige_idle.png`
   - Add `Rigidbody2D` (Dynamic, freeze Z rotation)
   - Add `CapsuleCollider2D`
   - Add `PlayerController` script
   - Add `CoinCollector` script
   - Add `PlayerInput` component, assign InputSystem_Actions

3. **Create Coin Prefab**:
   - Create empty GameObject named "Coin"
   - Add `SpriteRenderer` with `coin_gold.png`
   - Add `CircleCollider2D` (Is Trigger = true)
   - Add `Coin` script
   - Set tag to "Coin"

4. **Set up Scene**:
   - Add GameManager to scene
   - Add ground platforms using terrain tiles
   - Place coins around the level
   - Position player above ground

## Project Structure

```
React-UI/
├── Assets/
│   ├── Art/
│   │   └── kenney_new-platformer-pack-1.1/   # Platformer sprites & sounds
│   │       ├── Sprites/
│   │       │   ├── Characters/Default/       # Player sprites (idle, walk, jump, etc.)
│   │       │   ├── Tiles/Default/            # Terrain, coins, gems, keys
│   │       │   ├── Enemies/Default/          # Enemy sprites
│   │       │   └── Backgrounds/Default/      # Background images
│   │       └── Sounds/                       # Sound effects (sfx_coin, sfx_jump, etc.)
│   ├── Scenes/
│   │   └── SampleScene.unity                  # Main game scene
│   ├── Scripts/
│   │   ├── Editor/
│   │   │   └── GameSetup.cs                   # Editor tools for setup
│   │   ├── Player/
│   │   │   ├── PlayerController.cs            # Movement & jumping
│   │   │   └── CoinCollector.cs               # Coin pickup handling
│   │   ├── Collectibles/
│   │   │   └── Coin.cs                        # Coin behavior
│   │   └── GameManager.cs                     # Global game state (singleton)
│   ├── Prefabs/                               # Created by GameSetup
│   │   ├── Player.prefab
│   │   ├── Coin.prefab
│   │   └── Ground.prefab
│   └── InputSystem_Actions.inputactions       # Input bindings (WASD, Space, etc.)
├── react-ui/                                  # (Future) React application
│   ├── src/
│   ├── package.json
│   └── vite.config.ts
└── AGENTS.md                                  # This file
```

## Game Controls

| Action | Keyboard | Gamepad |
|--------|----------|---------|
| Move | A/D or Arrow Keys | Left Stick |
| Jump | Space | South Button (A/X) |
| Sprint | Left Shift | Left Stick Press |

## Development Guidelines

### Unity Scripts
- Use Unity's new Input System for all player input
- Keep scripts focused on single responsibilities
- Use events/delegates for loose coupling between systems
- Log game state changes for debugging and future React integration

### Future React UI
- Use functional components with hooks
- TypeScript strict mode enabled
- State management via React Context or Zustand
- WebSocket connection managed in a custom hook

## Script Details

### PlayerController.cs
Handles player movement and jumping using Unity's new Input System.

**Key Features:**
- Rigidbody2D-based physics movement
- Variable jump height (hold for higher jump)
- Coyote time (jump grace period after leaving platform)
- Jump buffering (queue jump before landing)
- Sprite flipping based on movement direction

**Configurable Parameters:**
- `moveSpeed`: Horizontal movement speed (default: 8)
- `jumpForce`: Initial jump velocity (default: 14)
- `coyoteTime`: Time after leaving platform where jump is still allowed (default: 0.15s)
- `groundCheckRadius`: Radius for ground overlap check (default: 0.2)
- `groundLayer`: LayerMask for what counts as ground

### CoinCollector.cs
Handles coin collection and tracking.

**Key Features:**
- Detects coin pickups via trigger collision
- Logs "Coins: {count}" to console on collection
- Static events for external listeners (`OnCoinCollected`, `OnCoinCountChanged`)
- Notifies GameManager of collection

### Coin.cs
Individual coin behavior.

**Key Features:**
- Optional bobbing animation
- Optional rotation animation
- Ensures collider is set as trigger
- Tag validation warnings

### GameManager.cs
Singleton for global game state.

**Key Features:**
- Singleton pattern with `DontDestroyOnLoad`
- Tracks total coins across scene loads
- Game state enum (MainMenu, Playing, Paused, GameOver, Victory)
- Events for state changes (`OnTotalCoinsChanged`, `OnGameStateChanged`)
- `GetStateForUI()` method for future React integration

## AI Agent Instructions

When working on this project:

1. **Unity Scripts**: Located in `Assets/Scripts/`. Use C# with Unity 6 conventions.
2. **Prefabs**: Create via Unity MCP tools or Editor scripts, store in `Assets/Prefabs/`.
3. **Assets**: Use sprites from `Assets/Art/kenney_new-platformer-pack-1.1/`.
4. **Testing**: Use Unity's Play mode to test gameplay.
5. **React UI**: Will be in `react-ui/` directory (not yet created).

### Important Notes for AI Agents

- **Ground Detection**: Player uses `groundLayer` LayerMask. Ensure ground objects are on the "Ground" layer.
- **Coin Tag**: Coins must have the "Coin" tag for collection to work.
- **Input System**: Player uses Unity's new Input System. The `InputSystem_Actions.inputactions` asset defines all controls.
- **Events**: Use `CoinCollector.OnCoinCollected` and `GameManager.OnTotalCoinsChanged` events to react to game state changes.
- **Future React Bridge**: The `GameManager.BroadcastStateToUI()` method is a placeholder for WebSocket communication.

## References

- [Kenney Platformer Pack](https://kenney.nl/assets/platformer-pack-redux)
- [Unity Input System](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.7/manual/index.html)
- [React Documentation](https://react.dev/)
- [Vite Documentation](https://vitejs.dev/)
