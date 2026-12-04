# PR guide

Every PR follows this format.

## Title

`<type>: <what you did>`. Write it in lowercase, in the imperative mood, and keep it under 70 characters.
Types: `feat`, `fix`, `docs`, `chore`, `refactor`, `test`.

## Description

- One bullet per change, in plain English
- Name the system or file area it touches

**Human check:**
- One bullet per step a person runs in the game to confirm it works

Closes #<issue number>

## Example

Title: `feat: panel view to clean dirt off solar panels`

- Solar panels collect dirt patches that lower their output
- New panel view lets the player wipe the dirt off
- HUD shows when a panel is dirty

**Human check:**
- Start a night and wait for a panel to get dirty
- Open the panel view and clean it
- Output goes back up

Closes #<n>
