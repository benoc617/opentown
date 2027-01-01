using System.Collections.Generic;
using UnityEngine;

namespace OpenTown
{
    /// Real buildings that have a model of their own (`Editor/Art/LandmarkArt`). The map's block still stands
    /// behind each, unseen, as what people and vehicles run into. Put it where nothing is merged: these meshes
    /// are too big for static batching.
    public static class Landmarks
    {
        /// What a slot is painted when a building doesn't say.
        static readonly Dictionary<ArtSlot, Color> Usual = new()
        {
            [ArtSlot.Brick] = new(0.56f, 0.24f, 0.18f), [ArtSlot.Stone] = new(0.66f, 0.63f, 0.57f), [ArtSlot.Brownstone] = new(0.52f, 0.3f, 0.23f),
            [ArtSlot.Slate] = new(0.33f, 0.36f, 0.42f), [ArtSlot.Glass] = new(0.12f, 0.17f, 0.22f), [ArtSlot.Door] = new(0.36f, 0.22f, 0.12f),
            [ArtSlot.Sash] = new(0.86f, 0.85f, 0.8f), [ArtSlot.Trim] = new(0.3f, 0.2f, 0.16f), [ArtSlot.Metal] = new(0.33f, 0.4f, 0.37f),
            [ArtSlot.Gilt] = new(0.85f, 0.67f, 0.26f), [ArtSlot.Lens] = new(1, 0.88f, 0.6f), [ArtSlot.Red] = new(0.55f, 0.07f, 0.08f),
            [ArtSlot.White] = new(0.9f, 0.9f, 0.88f), [ArtSlot.Paint] = new(0.7f, 0.7f, 0.68f), [ArtSlot.Accent] = new(0.4f, 0.42f, 0.45f),
            [ArtSlot.Siding] = new(0.82f, 0.8f, 0.74f),
        };

        /// Each building by its name on the map (or "#" and its number, for one with no name): its asset, and
        /// the slots it paints its own colour. One entry a building.
        static readonly Dictionary<string, (string asset, Dictionary<ArtSlot, Color> colours)> Known = new()
        {
            ["Cambridge City Hall"] = ("CityHall", new() { [ArtSlot.Stone] = new(0.76f, 0.7f, 0.59f), [ArtSlot.Trim] = new(0.17f, 0.27f, 0.12f) }),
            ["Lafayette Square Fire Station"] = ("FireStation", new() { [ArtSlot.Door] = new(0.12f, 0.36f, 0.34f) }),
            // Dark red brick, brownstone, pale granite, verdigris copper and pale blue-green doors.
            ["Saint Mary of the Annunciation"] = ("SaintMary", new()
            {
                [ArtSlot.Brick] = new(0.44f, 0.15f, 0.12f), [ArtSlot.Brownstone] = new(0.46f, 0.25f, 0.19f), [ArtSlot.Stone] = new(0.74f, 0.72f, 0.68f),
                [ArtSlot.Slate] = new(0.38f, 0.42f, 0.42f), [ArtSlot.Metal] = new(0.25f, 0.52f, 0.44f), [ArtSlot.Accent] = new(0.46f, 0.76f, 0.64f), [ArtSlot.Door] = new(0.47f, 0.69f, 0.64f),
            }),
            // White boards, brown trim, a buff brick storey and dark red doors.
            ["Saint Paul African Methodist Episcopal Church"] = ("SaintPaul", new()
            {
                [ArtSlot.Paint] = new(0.93f, 0.92f, 0.88f), [ArtSlot.Brick] = new(0.7f, 0.53f, 0.33f), [ArtSlot.Brownstone] = new(0.38f, 0.3f, 0.23f),
                [ArtSlot.Trim] = new(0.27f, 0.17f, 0.12f), [ArtSlot.Slate] = new(0.28f, 0.24f, 0.22f), [ArtSlot.Glass] = new(0.17f, 0.13f, 0.18f),
                [ArtSlot.Door] = new(0.42f, 0.08f, 0.07f),
            }),
            ["907 Main"] = ("MainStreetHotel", new()
            {
                [ArtSlot.Brick] = new(0.63f, 0.3f, 0.19f), [ArtSlot.Trim] = new(0.17f, 0.23f, 0.19f), [ArtSlot.Slate] = new(0.22f, 0.26f, 0.23f),
                [ArtSlot.Stone] = new(0.72f, 0.7f, 0.66f), [ArtSlot.Brownstone] = new(0.7f, 0.54f, 0.4f), [ArtSlot.Sash] = new(0.33f, 0.41f, 0.35f), [ArtSlot.Glass] = new(0.2f, 0.27f, 0.32f),
                [ArtSlot.Accent] = new(0.31f, 0.41f, 0.35f), [ArtSlot.Metal] = new(0.7f, 0.72f, 0.72f), [ArtSlot.Paint] = new(0.69f, 0.63f, 0.52f),
                [ArtSlot.Leaf] = new(0.2f, 0.3f, 0.13f),
            }),
            ["Cambridge Post Office"] = ("PostOffice", new()
            {
                [ArtSlot.Stone] = new(0.87f, 0.86f, 0.83f), [ArtSlot.Metal] = new(0.2f, 0.21f, 0.22f), [ArtSlot.Door] = new(0.74f, 0.73f, 0.69f),
                [ArtSlot.Paint] = new(0.62f, 0.62f, 0.6f), [ArtSlot.Slate] = new(0.46f, 0.52f, 0.5f), [ArtSlot.Accent] = new(0.1f, 0.14f, 0.34f),
            }),
            ["Central Square Building"] = ("CentralSquareBuilding", new()
            {
                [ArtSlot.Stone] = new(0.8f, 0.68f, 0.5f), [ArtSlot.Brownstone] = new(0.36f, 0.25f, 0.17f), [ArtSlot.Brick] = new(0.68f, 0.31f, 0.18f),
                [ArtSlot.Metal] = new(0.25f, 0.19f, 0.13f), [ArtSlot.Glass] = new(0.2f, 0.29f, 0.27f), [ArtSlot.Trim] = new(0.12f, 0.09f, 0.07f),
                [ArtSlot.Accent] = new(0.56f, 0.45f, 0.3f), [ArtSlot.Paint] = new(0.17f, 0.17f, 0.18f),
            }),
            ["Margaret Fuller House"] = ("FullerHouse", new()
            {
                [ArtSlot.Siding] = new(0.86f, 0.68f, 0.34f), [ArtSlot.Brick] = new(0.5f, 0.16f, 0.13f), [ArtSlot.Slate] = new(0.64f, 0.66f, 0.66f),
                [ArtSlot.Sash] = new(0.93f, 0.92f, 0.87f), [ArtSlot.Door] = new(0.17f, 0.2f, 0.19f), [ArtSlot.Trim] = new(0.56f, 0.42f, 0.24f),
                [ArtSlot.Metal] = new(0.55f, 0.58f, 0.6f), [ArtSlot.Accent] = new(0.34f, 0.16f, 0.09f), [ArtSlot.Leaf] = new(0.2f, 0.33f, 0.12f),
            }),
            ["Market Central"] = ("MarketCentral", new()
            {
                [ArtSlot.Brick] = new(0.4f, 0.25f, 0.27f), [ArtSlot.White] = new(0.86f, 0.89f, 0.93f), [ArtSlot.Glass] = new(0.22f, 0.34f, 0.35f), [ArtSlot.Paint] = new(0.62f, 0.59f, 0.55f),
                [ArtSlot.Accent] = new(0.22f, 0.23f, 0.25f), [ArtSlot.Metal] = new(0.55f, 0.57f, 0.58f), [ArtSlot.Trim] = new(0.7f, 0.69f, 0.66f),
                [ArtSlot.Red] = new(0.62f, 0.35f, 0.2f), [ArtSlot.Leaf] = new(0.25f, 0.36f, 0.18f),
            }),
            ["Central Plaza"] = ("CentralPlaza", new()
            {
                [ArtSlot.Trim] = new(0.64f, 0.61f, 0.54f), [ArtSlot.Glass] = new(0.2f, 0.16f, 0.12f), [ArtSlot.Accent] = new(0.36f, 0.37f, 0.35f),
                [ArtSlot.Metal] = new(0.46f, 0.46f, 0.45f),
            }),
            ["Cambridge Senior Center"] = ("AvenueSeniorCenter", new()
            {
                [ArtSlot.Brick] = new(0.47f, 0.2f, 0.15f), [ArtSlot.Stone] = new(0.62f, 0.62f, 0.54f), [ArtSlot.Accent] = new(0.22f, 0.5f, 0.43f),
                [ArtSlot.Sash] = new(0.9f, 0.89f, 0.83f), [ArtSlot.Paint] = new(0.8f, 0.8f, 0.76f),
            }),
            // The stone block on the Inman Street corner.
            ["#29889724"] = ("AvenueInmanCorner", new()
            {
                [ArtSlot.Stone] = new(0.62f, 0.49f, 0.34f), [ArtSlot.Brownstone] = new(0.47f, 0.22f, 0.16f), [ArtSlot.Brick] = new(0.5f, 0.24f, 0.18f),
                [ArtSlot.Metal] = new(0.14f, 0.27f, 0.22f), [ArtSlot.Slate] = new(0.66f, 0.28f, 0.18f), [ArtSlot.Trim] = new(0.16f, 0.14f, 0.12f),
                [ArtSlot.Paint] = new(0.78f, 0.76f, 0.7f),
            }),
            ["#29680218"] = ("AvenueEast729", new()
            {
                [ArtSlot.Accent] = new(0.05f, 0.17f, 0.55f), [ArtSlot.Metal] = new(0.07f, 0.37f, 0.27f), [ArtSlot.Paint] = new(0.45f, 0.46f, 0.47f),
                [ArtSlot.Trim] = new(0.2f, 0.15f, 0.12f), [ArtSlot.Brick] = new(0.55f, 0.35f, 0.26f), [ArtSlot.Stone] = new(0.5f, 0.48f, 0.44f),
            }),
            ["Gas-Light Company Building"] = ("AvenueGasLight", new()
            {
                [ArtSlot.Stone] = new(0.77f, 0.71f, 0.59f), [ArtSlot.Sash] = new(0.1f, 0.1f, 0.09f), [ArtSlot.Metal] = new(0.38f, 0.45f, 0.38f),
                [ArtSlot.Paint] = new(0.86f, 0.86f, 0.84f), [ArtSlot.Accent] = new(0.08f, 0.12f, 0.24f), [ArtSlot.Red] = new(0.75f, 0.3f, 0.08f),
            }),
            ["#1164511132"] = ("AvenueSidingPair", new()
            {
                [ArtSlot.Siding] = new(0.6f, 0.42f, 0.3f), [ArtSlot.Metal] = new(0.16f, 0.33f, 0.27f), [ArtSlot.Paint] = new(0.55f, 0.57f, 0.56f),
                [ArtSlot.Slate] = new(0.25f, 0.24f, 0.24f),
            }),
            ["#1164511133"] = ("AvenueWest704", new()
            {
                [ArtSlot.Brick] = new(0.62f, 0.49f, 0.33f), [ArtSlot.Stone] = new(0.64f, 0.58f, 0.47f), [ArtSlot.Accent] = new(0.07f, 0.2f, 0.52f),
                [ArtSlot.Trim] = new(0.19f, 0.15f, 0.12f),
            }),
            ["#29680231"] = ("AvenueWest698", new()
            {
                [ArtSlot.Brick] = new(0.47f, 0.35f, 0.25f), [ArtSlot.Stone] = new(0.58f, 0.52f, 0.43f), [ArtSlot.Red] = new(0.48f, 0.19f, 0.12f),
                [ArtSlot.White] = new(0.86f, 0.87f, 0.85f),
            }),
            ["#29680232"] = ("AvenueStonePiers", new()
            {
                [ArtSlot.Brick] = new(0.5f, 0.28f, 0.2f), [ArtSlot.Brownstone] = new(0.6f, 0.52f, 0.41f), [ArtSlot.Trim] = new(0.1f, 0.11f, 0.11f),
                [ArtSlot.White] = new(0.68f, 0.65f, 0.58f), [ArtSlot.Metal] = new(0.46f, 0.48f, 0.48f),
            }),
            // Pale limestone on grey granite, brass doors and dark window frames.
            ["Savings Bank Building"] = ("AvenueSavingsBank", new()
            {
                [ArtSlot.Stone] = new(0.77f, 0.73f, 0.64f), [ArtSlot.Brownstone] = new(0.66f, 0.64f, 0.59f), [ArtSlot.Sash] = new(0.19f, 0.18f, 0.15f),
                [ArtSlot.Gilt] = new(0.66f, 0.52f, 0.24f), [ArtSlot.Metal] = new(0.12f, 0.14f, 0.13f), [ArtSlot.Paint] = new(0.38f, 0.38f, 0.37f),
            }),
            ["#1164511134"] = ("AvenueWest684", new()
            {
                [ArtSlot.Brick] = new(0.54f, 0.22f, 0.16f), [ArtSlot.Brownstone] = new(0.6f, 0.52f, 0.41f), [ArtSlot.Slate] = new(0.2f, 0.25f, 0.28f),
                [ArtSlot.Trim] = new(0.08f, 0.15f, 0.13f), [ArtSlot.Sash] = new(0.16f, 0.16f, 0.15f),
                [ArtSlot.Metal] = new(0.42f, 0.44f, 0.44f),
            }),
            // Grey-beige clapboard, red brick, cream stone and black shopfronts.
            ["#29589984"] = ("AvenueProspectCorner", new()
            {
                [ArtSlot.Siding] = new(0.62f, 0.58f, 0.5f), [ArtSlot.Brick] = new(0.6f, 0.23f, 0.14f), [ArtSlot.Stone] = new(0.72f, 0.66f, 0.52f),
                [ArtSlot.Sash] = new(0.9f, 0.89f, 0.83f), [ArtSlot.Trim] = new(0.08f, 0.11f, 0.1f), [ArtSlot.Slate] = new(0.3f, 0.3f, 0.31f),
                [ArtSlot.Dark] = new(0.06f, 0.06f, 0.07f), [ArtSlot.Metal] = new(0.4f, 0.41f, 0.41f),
            }),
            ["#29825391"] = ("AvenueEast625", new()
            {
                [ArtSlot.Brick] = new(0.52f, 0.22f, 0.15f), [ArtSlot.Stone] = new(0.76f, 0.7f, 0.58f), [ArtSlot.Paint] = new(0.8f, 0.78f, 0.72f),
                [ArtSlot.Sash] = new(0.18f, 0.17f, 0.15f), [ArtSlot.Trim] = new(0.1f, 0.12f, 0.12f), [ArtSlot.Metal] = new(0.36f, 0.55f, 0.43f),
                [ArtSlot.Accent] = new(0.22f, 0.25f, 0.23f),
            }),
            ["#824959626"] = ("AvenueEssexCorner", new()
            {
                [ArtSlot.Brick] = new(0.66f, 0.31f, 0.2f), [ArtSlot.Stone] = new(0.8f, 0.76f, 0.66f), [ArtSlot.Paint] = new(0.78f, 0.76f, 0.7f),
                [ArtSlot.Sash] = new(0.13f, 0.19f, 0.17f), [ArtSlot.Trim] = new(0.09f, 0.1f, 0.1f), [ArtSlot.Accent] = new(0.16f, 0.4f, 0.22f),
                [ArtSlot.Metal] = new(0.42f, 0.43f, 0.43f),
            }),
            ["Barron Building"] = ("AvenueBarron", new()
            {
                [ArtSlot.White] = new(0.93f, 0.89f, 0.78f), [ArtSlot.Trim] = new(0.09f, 0.1f, 0.11f), [ArtSlot.Accent] = new(0.09f, 0.19f, 0.15f),
                [ArtSlot.Brick] = new(0.5f, 0.24f, 0.17f), [ArtSlot.Brownstone] = new(0.5f, 0.4f, 0.32f), [ArtSlot.Sash] = new(0.82f, 0.82f, 0.78f),
                [ArtSlot.Dark] = new(0.04f, 0.05f, 0.05f), [ArtSlot.Metal] = new(0.17f, 0.19f, 0.21f),
            }),
            ["Odd Fellows Hall"] = ("AvenueOddFellows", new()
            {
                [ArtSlot.Brick] = new(0.58f, 0.22f, 0.15f), [ArtSlot.Brownstone] = new(0.52f, 0.2f, 0.14f), [ArtSlot.Trim] = new(0.1f, 0.12f, 0.11f),
                [ArtSlot.Accent] = new(0.75f, 0.56f, 0.18f), [ArtSlot.Metal] = new(0.24f, 0.28f, 0.3f), [ArtSlot.Red] = new(0.52f, 0.08f, 0.09f), [ArtSlot.Paint] = new(0.3f, 0.29f, 0.28f),
            }),
            ["#1159718852"] = ("AvenueEast515", new()
            {
                [ArtSlot.White] = new(0.82f, 0.78f, 0.68f), [ArtSlot.Brownstone] = new(0.5f, 0.5f, 0.48f), [ArtSlot.Metal] = new(0.55f, 0.68f, 0.57f),
                [ArtSlot.Accent] = new(0.52f, 0.43f, 0.33f), [ArtSlot.Paint] = new(0.82f, 0.83f, 0.82f), [ArtSlot.Door] = new(0.36f, 0.22f, 0.12f), [ArtSlot.Trim] = new(0.18f, 0.12f, 0.08f),
            }),
            ["#1159718848"] = ("AvenueStoneFront", new()
            {
                [ArtSlot.Stone] = new(0.68f, 0.66f, 0.61f), [ArtSlot.Brownstone] = new(0.42f, 0.41f, 0.39f), [ArtSlot.Brick] = new(0.5f, 0.24f, 0.18f), [ArtSlot.Paint] = new(0.3f, 0.29f, 0.28f),
            }),
            ["#1159718846"] = ("AvenueCharcoalStore", new()
            {
                [ArtSlot.Paint] = new(0.2f, 0.19f, 0.19f), [ArtSlot.Accent] = new(0.26f, 0.25f, 0.24f), [ArtSlot.Brick] = new(0.48f, 0.23f, 0.17f),
                [ArtSlot.Metal] = new(0.3f, 0.38f, 0.33f), [ArtSlot.Stone] = new(0.55f, 0.53f, 0.5f),
            }),
            ["#1159718849"] = ("AvenueRedFront", new()
            {
                [ArtSlot.Red] = new(0.5f, 0.07f, 0.06f), [ArtSlot.Brick] = new(0.48f, 0.21f, 0.15f), [ArtSlot.Trim] = new(0.1f, 0.07f, 0.06f), [ArtSlot.Paint] = new(0.3f, 0.29f, 0.28f),
            }),
            ["#29590190"] = ("AvenueGlassRoof", new()
            {
                [ArtSlot.Stone] = new(0.64f, 0.56f, 0.45f), [ArtSlot.Brownstone] = new(0.35f, 0.3f, 0.26f), [ArtSlot.Brick] = new(0.4f, 0.19f, 0.14f),
                [ArtSlot.Accent] = new(0.62f, 0.72f, 0.76f), [ArtSlot.Door] = new(0.45f, 0.45f, 0.44f), [ArtSlot.Paint] = new(0.3f, 0.29f, 0.28f),
            }),
            ["#1159718845"] = ("AvenueArchedBlock", new()
            {
                [ArtSlot.Brick] = new(0.47f, 0.19f, 0.13f), [ArtSlot.Brownstone] = new(0.76f, 0.6f, 0.37f), [ArtSlot.Stone] = new(0.66f, 0.58f, 0.46f),
                [ArtSlot.Metal] = new(0.27f, 0.32f, 0.2f), [ArtSlot.Trim] = new(0.09f, 0.11f, 0.1f), [ArtSlot.Door] = new(0.12f, 0.09f, 0.08f), [ArtSlot.Paint] = new(0.3f, 0.29f, 0.28f),
            }),
            ["#1110799060"] = ("AvenueEast599", new()
            {
                [ArtSlot.Stone] = new(0.72f, 0.68f, 0.59f), [ArtSlot.Brownstone] = new(0.53f, 0.49f, 0.42f), [ArtSlot.Brick] = new(0.55f, 0.25f, 0.18f), [ArtSlot.Sash] = new(0.16f, 0.14f, 0.12f), [ArtSlot.Metal] = new(0.17f, 0.18f, 0.19f), [ArtSlot.Trim] = new(0.13f, 0.12f, 0.12f), [ArtSlot.Bark] = new(0.3f, 0.3f, 0.31f),
            }),
            ["#1110799061"] = ("AvenueEast589", new()
            {
                [ArtSlot.Brick] = new(0.64f, 0.37f, 0.23f), [ArtSlot.Brownstone] = new(0.52f, 0.22f, 0.17f), [ArtSlot.Sash] = new(0.14f, 0.11f, 0.1f), [ArtSlot.Paint] = new(0.09f, 0.11f, 0.16f), [ArtSlot.Trim] = new(0.05f, 0.06f, 0.09f), [ArtSlot.Accent] = new(0.17f, 0.5f, 0.53f), [ArtSlot.Red] = new(0.72f, 0.33f, 0.52f), [ArtSlot.Leaf] = new(0.1f, 0.27f, 0.22f), [ArtSlot.White] = new(0.82f, 0.78f, 0.66f), [ArtSlot.Bark] = new(0.3f, 0.3f, 0.31f),
            }),
            ["#29790307"] = ("AvenueBlueBlock", new()
            {
                [ArtSlot.Paint] = new(0.34f, 0.41f, 0.48f), [ArtSlot.Trim] = new(0.24f, 0.29f, 0.37f), [ArtSlot.Metal] = new(0.15f, 0.18f, 0.23f), [ArtSlot.Sash] = new(0.88f, 0.88f, 0.86f), [ArtSlot.Brick] = new(0.48f, 0.25f, 0.19f), [ArtSlot.Accent] = new(0.68f, 0.49f, 0.24f), [ArtSlot.Stone] = new(0.63f, 0.61f, 0.57f), [ArtSlot.Red] = new(0.6f, 0.09f, 0.07f), [ArtSlot.Bark] = new(0.3f, 0.3f, 0.31f),
            }),
            ["H Mart"] = ("AvenueEast581", new()
            {
                [ArtSlot.Paint] = new(0.79f, 0.68f, 0.53f), [ArtSlot.Accent] = new(0.58f, 0.32f, 0.25f), [ArtSlot.White] = new(0.86f, 0.81f, 0.7f), [ArtSlot.Sash] = new(0.2f, 0.2f, 0.2f), [ArtSlot.Metal] = new(0.46f, 0.48f, 0.51f), [ArtSlot.Trim] = new(0.07f, 0.07f, 0.08f), [ArtSlot.Brick] = new(0.55f, 0.27f, 0.19f), [ArtSlot.Stone] = new(0.62f, 0.59f, 0.53f), [ArtSlot.Bark] = new(0.3f, 0.3f, 0.31f),
            }),
            ["#32608039"] = ("AvenueYellowBlock", new()
            {
                [ArtSlot.Paint] = new(0.85f, 0.72f, 0.46f), [ArtSlot.Stone] = new(0.8f, 0.7f, 0.5f), [ArtSlot.Sash] = new(0.17f, 0.15f, 0.12f), [ArtSlot.Trim] = new(0.1f, 0.09f, 0.08f), [ArtSlot.White] = new(0.87f, 0.85f, 0.78f), [ArtSlot.Accent] = new(0.06f, 0.22f, 0.14f), [ArtSlot.Leaf] = new(0.5f, 0.62f, 0.13f), [ArtSlot.Brick] = new(0.69f, 0.29f, 0.2f), [ArtSlot.Brownstone] = new(0.4f, 0.17f, 0.13f), [ArtSlot.Bark] = new(0.3f, 0.3f, 0.31f),
            }),
            ["#29907521"] = ("AvenuePearlCorner", new()
            {
                [ArtSlot.Paint] = new(0.83f, 0.81f, 0.74f), [ArtSlot.Brick] = new(0.48f, 0.22f, 0.16f), [ArtSlot.Sash] = new(0.12f, 0.13f, 0.13f), [ArtSlot.Trim] = new(0.1f, 0.1f, 0.1f), [ArtSlot.Accent] = new(0.17f, 0.29f, 0.25f), [ArtSlot.Stone] = new(0.68f, 0.65f, 0.58f), [ArtSlot.Metal] = new(0.42f, 0.52f, 0.47f), [ArtSlot.Bark] = new(0.3f, 0.3f, 0.31f),
            }),
            ["#29628937"] = ("AvenueEast541", new()
            {
                [ArtSlot.Trim] = new(0.055f, 0.055f, 0.062f), [ArtSlot.Paint] = new(0.74f, 0.71f, 0.62f), [ArtSlot.Metal] = new(0.2f, 0.21f, 0.23f), [ArtSlot.Accent] = new(0.16f, 0.46f, 0.5f), [ArtSlot.Red] = new(0.65f, 0.28f, 0.2f), [ArtSlot.Leaf] = new(0.14f, 0.27f, 0.3f), [ArtSlot.White] = new(0.8f, 0.8f, 0.77f), [ArtSlot.Brick] = new(0.42f, 0.22f, 0.17f), [ArtSlot.Bark] = new(0.3f, 0.3f, 0.31f),
            }),
            ["Kennedy Building"] = ("NamedKennedy", new()
            {
                [ArtSlot.Brick] = new(0.55f, 0.27f, 0.17f), [ArtSlot.Brownstone] = new(0.5f, 0.3f, 0.22f), [ArtSlot.Metal] = new(0.34f, 0.58f, 0.5f), [ArtSlot.Accent] = new(0.22f, 0.4f, 0.35f), [ArtSlot.Dark] = new(0.08f, 0.08f, 0.08f), [ArtSlot.Door] = new(0.16f, 0.12f, 0.09f),
            }),
            ["Salvation Army Cambridge Corps"] = ("NamedCorpsHall", new()
            {
                [ArtSlot.Brick] = new(0.5f, 0.23f, 0.17f), [ArtSlot.Stone] = new(0.62f, 0.6f, 0.55f), [ArtSlot.Accent] = new(0.22f, 0.38f, 0.62f), [ArtSlot.Red] = new(0.52f, 0.07f, 0.07f), [ArtSlot.White] = new(0.86f, 0.86f, 0.84f),
            }),
            ["Takeda"] = ("NamedLabBlock", new()
            {
                [ArtSlot.Brick] = new(0.55f, 0.24f, 0.18f), [ArtSlot.Stone] = new(0.68f, 0.6f, 0.5f), [ArtSlot.Brownstone] = new(0.38f, 0.3f, 0.27f), [ArtSlot.Metal] = new(0.52f, 0.54f, 0.52f), [ArtSlot.Paint] = new(0.24f, 0.24f, 0.25f), [ArtSlot.Accent] = new(0.27f, 0.18f, 0.36f), [ArtSlot.Glass] = new(0.2f, 0.3f, 0.3f), [ArtSlot.Door] = new(0.3f, 0.3f, 0.31f),
            }),
            ["Union Baptist Church"] = ("NamedUnionBaptist", new()
            {
                [ArtSlot.Siding] = new(0.86f, 0.87f, 0.86f), [ArtSlot.Brick] = new(0.57f, 0.25f, 0.18f), [ArtSlot.Brownstone] = new(0.46f, 0.3f, 0.24f), [ArtSlot.Trim] = new(0.07f, 0.07f, 0.08f), [ArtSlot.Slate] = new(0.24f, 0.25f, 0.28f), [ArtSlot.Door] = new(0.76f, 0.48f, 0.13f), [ArtSlot.Stone] = new(0.64f, 0.6f, 0.54f),
            }),
            ["Rush Memorial African Methodist Episcopal Zion Church"] = ("NamedRushMemorial", new()
            {
                [ArtSlot.Siding] = new(0.82f, 0.74f, 0.46f), [ArtSlot.Slate] = new(0.27f, 0.28f, 0.29f), [ArtSlot.Red] = new(0.3f, 0.07f, 0.09f), [ArtSlot.Stone] = new(0.55f, 0.53f, 0.5f), [ArtSlot.Sash] = new(0.9f, 0.9f, 0.87f),
            }),
            ["Zion Pentecostal Tabernacle Church"] = ("NamedZionPentecostal", new()
            {
                [ArtSlot.Siding] = new(0.9f, 0.89f, 0.85f), [ArtSlot.Trim] = new(0.33f, 0.2f, 0.12f), [ArtSlot.Slate] = new(0.23f, 0.21f, 0.2f), [ArtSlot.Red] = new(0.4f, 0.14f, 0.1f), [ArtSlot.Door] = new(0.82f, 0.7f, 0.5f), [ArtSlot.Accent] = new(0.62f, 0.43f, 0.22f),
            }),
            ["Pentecostal Tabernacle"] = ("NamedPentecostal", new()
            {
                [ArtSlot.Siding] = new(0.8f, 0.75f, 0.6f), [ArtSlot.Brick] = new(0.6f, 0.1f, 0.08f), [ArtSlot.Slate] = new(0.24f, 0.25f, 0.29f), [ArtSlot.Door] = new(0.35f, 0.16f, 0.08f), [ArtSlot.Glass] = new(0.24f, 0.23f, 0.21f), [ArtSlot.Stone] = new(0.6f, 0.58f, 0.54f),
            }),
            ["Squirrel Brand Building"] = ("NamedSquirrel", new()
            {
                [ArtSlot.Brick] = new(0.57f, 0.25f, 0.17f), [ArtSlot.Stone] = new(0.72f, 0.68f, 0.6f), [ArtSlot.Brownstone] = new(0.4f, 0.36f, 0.33f), [ArtSlot.Sash] = new(0.68f, 0.7f, 0.7f), [ArtSlot.Trim] = new(0.12f, 0.08f, 0.07f), [ArtSlot.Metal] = new(0.45f, 0.47f, 0.48f),
            }),
            ["Aletheia Church"] = ("NamedAletheia", new()
            {
                [ArtSlot.Accent] = new(0.72f, 0.52f, 0.31f), [ArtSlot.Brownstone] = new(0.34f, 0.23f, 0.14f), [ArtSlot.Slate] = new(0.2f, 0.22f, 0.23f), [ArtSlot.Paint] = new(0.72f, 0.57f, 0.43f), [ArtSlot.Metal] = new(0.16f, 0.18f, 0.19f), [ArtSlot.Brick] = new(0.4f, 0.22f, 0.17f),
            }),
            ["Cambridge Brands"] = ("NamedCandyWorks", new()
            {
                [ArtSlot.Paint] = new(0.89f, 0.87f, 0.8f), [ArtSlot.Accent] = new(0.66f, 0.68f, 0.64f), [ArtSlot.Metal] = new(0.44f, 0.46f, 0.43f), [ArtSlot.Glass] = new(0.24f, 0.34f, 0.38f), [ArtSlot.Stone] = new(0.6f, 0.58f, 0.54f), [ArtSlot.Trim] = new(0.2f, 0.22f, 0.15f),
            }),
            ["Saint Peter's Episcopal Church"] = ("NamedSaintPeter", new()
            {
                [ArtSlot.Brick] = new(0.43f, 0.17f, 0.13f), [ArtSlot.Brownstone] = new(0.72f, 0.68f, 0.57f), [ArtSlot.Stone] = new(0.62f, 0.6f, 0.55f), [ArtSlot.Paint] = new(0.76f, 0.68f, 0.5f), [ArtSlot.Slate] = new(0.38f, 0.4f, 0.4f), [ArtSlot.Door] = new(0.36f, 0.18f, 0.09f), [ArtSlot.Metal] = new(0.16f, 0.2f, 0.18f), [ArtSlot.Dark] = new(0.06f, 0.05f, 0.05f), [ArtSlot.Glass] = new(0.17f, 0.18f, 0.2f), [ArtSlot.Sash] = new(0.85f, 0.84f, 0.79f),
            }),
            ["Lombardi Municipal Building"] = ("NamedLombardi", new()
            {
                [ArtSlot.Stone] = new(0.76f, 0.7f, 0.57f), [ArtSlot.Brownstone] = new(0.57f, 0.52f, 0.43f), [ArtSlot.Accent] = new(0.13f, 0.38f, 0.42f), [ArtSlot.Glass] = new(0.16f, 0.28f, 0.33f), [ArtSlot.Metal] = new(0.45f, 0.46f, 0.46f),
            }),
            ["Charles Montague House"] = ("NamedMontague", new()
            {
                [ArtSlot.Siding] = new(0.88f, 0.8f, 0.52f), [ArtSlot.Sash] = new(0.93f, 0.91f, 0.82f), [ArtSlot.Slate] = new(0.43f, 0.45f, 0.48f), [ArtSlot.Brick] = new(0.5f, 0.24f, 0.17f), [ArtSlot.Brownstone] = new(0.5f, 0.47f, 0.42f), [ArtSlot.Metal] = new(0.4f, 0.4f, 0.4f),
            }),
            ["YWCA"] = ("NamedYwca", new()
            {
                [ArtSlot.Paint] = new(0.62f, 0.55f, 0.42f), [ArtSlot.Sash] = new(0.88f, 0.85f, 0.76f), [ArtSlot.Stone] = new(0.72f, 0.68f, 0.58f), [ArtSlot.Slate] = new(0.3f, 0.28f, 0.26f), [ArtSlot.Trim] = new(0.3f, 0.23f, 0.17f), [ArtSlot.Brick] = new(0.46f, 0.22f, 0.16f), [ArtSlot.Dark] = new(0.05f, 0.05f, 0.05f), [ArtSlot.Door] = new(0.2f, 0.25f, 0.22f),
            }),
            ["Temple Place"] = ("NamedTemplePlace", new()
            {
                [ArtSlot.Paint] = new(0.6f, 0.64f, 0.66f), [ArtSlot.Accent] = new(0.27f, 0.31f, 0.35f), [ArtSlot.Metal] = new(0.43f, 0.48f, 0.49f), [ArtSlot.Glass] = new(0.27f, 0.36f, 0.4f), [ArtSlot.Dark] = new(0.08f, 0.09f, 0.1f), [ArtSlot.Gilt] = new(0.86f, 0.66f, 0.08f), [ArtSlot.Slate] = new(0.24f, 0.25f, 0.26f),
            }),
            ["Saint Mary Orthodox Church"] = ("NamedSaintMaryOrthodox", new()
            {
                [ArtSlot.Siding] = new(0.87f, 0.88f, 0.86f), [ArtSlot.White] = new(0.95f, 0.95f, 0.92f), [ArtSlot.Stone] = new(0.62f, 0.6f, 0.56f), [ArtSlot.Door] = new(0.42f, 0.2f, 0.08f), [ArtSlot.Accent] = new(0.45f, 0.46f, 0.46f), [ArtSlot.Slate] = new(0.3f, 0.31f, 0.32f), [ArtSlot.Glass] = new(0.13f, 0.17f, 0.27f), [ArtSlot.Dark] = new(0.1f, 0.1f, 0.1f),
            }),
            ["Christ the King Presbyterian Church"] = ("NamedChristTheKing", new()
            {
                [ArtSlot.Brick] = new(0.55f, 0.23f, 0.15f), [ArtSlot.Brownstone] = new(0.62f, 0.45f, 0.32f), [ArtSlot.Stone] = new(0.62f, 0.6f, 0.55f), [ArtSlot.Slate] = new(0.27f, 0.3f, 0.31f), [ArtSlot.Door] = new(0.45f, 0.09f, 0.07f), [ArtSlot.Dark] = new(0.07f, 0.06f, 0.06f), [ArtSlot.Metal] = new(0.22f, 0.2f, 0.18f), [ArtSlot.Trim] = new(0.25f, 0.16f, 0.12f),
            }),
            ["Cambridge City Hall Annex"] = ("NamedCityHallAnnex", new()
            {
                [ArtSlot.Brick] = new(0.57f, 0.2f, 0.13f), [ArtSlot.Brownstone] = new(0.72f, 0.64f, 0.5f), [ArtSlot.Dark] = new(0.07f, 0.08f, 0.08f), [ArtSlot.Door] = new(0.08f, 0.1f, 0.09f), [ArtSlot.Slate] = new(0.26f, 0.27f, 0.29f), [ArtSlot.Metal] = new(0.2f, 0.21f, 0.2f), [ArtSlot.Glass] = new(0.16f, 0.22f, 0.28f),
            }),
            ["Coffin Building"] = ("NamedCoffin", new()
            {
                [ArtSlot.Brick] = new(0.62f, 0.28f, 0.19f), [ArtSlot.Brownstone] = new(0.68f, 0.6f, 0.5f), [ArtSlot.Sash] = new(0.9f, 0.88f, 0.8f), [ArtSlot.Dark] = new(0.11f, 0.14f, 0.13f), [ArtSlot.Slate] = new(0.3f, 0.3f, 0.3f), [ArtSlot.Glass] = new(0.18f, 0.24f, 0.3f),
            }),
            ["Harvard Towers"] = ("NamedHarvardTowers", new()
            {
                [ArtSlot.Brick] = new(0.55f, 0.25f, 0.18f), [ArtSlot.Paint] = new(0.74f, 0.72f, 0.66f), [ArtSlot.Accent] = new(0.78f, 0.58f, 0.35f), [ArtSlot.White] = new(0.9f, 0.9f, 0.88f), [ArtSlot.Sash] = new(0.82f, 0.82f, 0.79f), [ArtSlot.Dark] = new(0.1f, 0.1f, 0.1f), [ArtSlot.Slate] = new(0.3f, 0.3f, 0.3f), [ArtSlot.Glass] = new(0.17f, 0.22f, 0.27f),
            }),
            ["U.S. Trust Building"] = ("NamedTrustTower", new()
            {
                [ArtSlot.Brick] = new(0.55f, 0.28f, 0.2f), [ArtSlot.Stone] = new(0.7f, 0.64f, 0.53f), [ArtSlot.Glass] = new(0.34f, 0.48f, 0.6f), [ArtSlot.Sash] = new(0.62f, 0.66f, 0.68f), [ArtSlot.Metal] = new(0.4f, 0.66f, 0.56f), [ArtSlot.Accent] = new(0.2f, 0.36f, 0.28f), [ArtSlot.Slate] = new(0.35f, 0.35f, 0.36f), [ArtSlot.Paint] = new(0.62f, 0.5f, 0.44f),
            }),
            ["50 Hampshire"] = ("NamedHampshireBlock", new()
            {
                [ArtSlot.Brick] = new(0.5f, 0.2f, 0.15f), [ArtSlot.White] = new(0.86f, 0.84f, 0.77f), [ArtSlot.Stone] = new(0.72f, 0.68f, 0.6f), [ArtSlot.Glass] = new(0.28f, 0.4f, 0.5f), [ArtSlot.Sash] = new(0.78f, 0.8f, 0.8f), [ArtSlot.Paint] = new(0.6f, 0.68f, 0.66f), [ArtSlot.Accent] = new(0.22f, 0.28f, 0.4f), [ArtSlot.Trim] = new(0.16f, 0.16f, 0.17f), [ArtSlot.Slate] = new(0.38f, 0.38f, 0.38f),
            }),
            ["210 Broadway Offices"] = ("NamedBroadwayOffices", new()
            {
                [ArtSlot.Brick] = new(0.57f, 0.25f, 0.17f), [ArtSlot.Stone] = new(0.68f, 0.65f, 0.58f), [ArtSlot.White] = new(0.82f, 0.81f, 0.77f), [ArtSlot.Metal] = new(0.62f, 0.64f, 0.64f), [ArtSlot.Glass] = new(0.22f, 0.33f, 0.41f), [ArtSlot.Sash] = new(0.74f, 0.76f, 0.77f), [ArtSlot.Gilt] = new(0.75f, 0.6f, 0.12f), [ArtSlot.Slate] = new(0.35f, 0.35f, 0.36f),
            }),
            ["200 Broadway"] = ("NamedClapboardHouse", new()
            {
                [ArtSlot.Siding] = new(0.76f, 0.73f, 0.66f), [ArtSlot.Accent] = new(0.82f, 0.56f, 0.74f), [ArtSlot.Trim] = new(0.09f, 0.08f, 0.08f), [ArtSlot.Brick] = new(0.5f, 0.22f, 0.17f), [ArtSlot.Sash] = new(0.16f, 0.12f, 0.12f), [ArtSlot.Glass] = new(0.18f, 0.24f, 0.3f), [ArtSlot.Paint] = new(0.66f, 0.62f, 0.54f), [ArtSlot.White] = new(0.8f, 0.78f, 0.74f), [ArtSlot.Slate] = new(0.3f, 0.3f, 0.3f),
            }),
            ["Kendall Square Life Science Center"] = ("NamedGlassLab", new()
            {
                [ArtSlot.White] = new(0.87f, 0.87f, 0.85f), [ArtSlot.Paint] = new(0.74f, 0.74f, 0.72f), [ArtSlot.Glass] = new(0.4f, 0.57f, 0.63f), [ArtSlot.Sash] = new(0.6f, 0.7f, 0.72f), [ArtSlot.Accent] = new(0.08f, 0.16f, 0.22f), [ArtSlot.Trim] = new(0.4f, 0.4f, 0.41f), [ArtSlot.Metal] = new(0.5f, 0.52f, 0.54f), [ArtSlot.Slate] = new(0.4f, 0.4f, 0.4f),
            }),
            ["Novartis Amenities Building"] = ("NamedAmenitiesBlock", new()
            {
                [ArtSlot.Brick] = new(0.66f, 0.55f, 0.4f), [ArtSlot.Stone] = new(0.68f, 0.66f, 0.6f), [ArtSlot.Paint] = new(0.56f, 0.56f, 0.54f), [ArtSlot.Glass] = new(0.19f, 0.27f, 0.3f), [ArtSlot.Sash] = new(0.17f, 0.23f, 0.23f), [ArtSlot.Metal] = new(0.66f, 0.68f, 0.7f), [ArtSlot.Slate] = new(0.4f, 0.4f, 0.39f),
            }),
            ["Jackson Building"] = ("NamedJacksonBuilding", new()
            {
                [ArtSlot.Paint] = new(0.64f, 0.63f, 0.61f), [ArtSlot.White] = new(0.76f, 0.75f, 0.72f), [ArtSlot.Glass] = new(0.11f, 0.14f, 0.18f), [ArtSlot.Sash] = new(0.13f, 0.13f, 0.13f), [ArtSlot.Metal] = new(0.5f, 0.52f, 0.53f), [ArtSlot.Slate] = new(0.36f, 0.36f, 0.36f),
            }),
            ["NW61 Random Hall"] = ("NamedRandomHall", new()
            {
                [ArtSlot.Brick] = new(0.6f, 0.45f, 0.3f), [ArtSlot.Stone] = new(0.57f, 0.51f, 0.41f), [ArtSlot.Trim] = new(0.13f, 0.11f, 0.1f), [ArtSlot.White] = new(0.82f, 0.81f, 0.78f), [ArtSlot.Sash] = new(0.17f, 0.16f, 0.15f), [ArtSlot.Accent] = new(0.13f, 0.28f, 0.22f), [ArtSlot.Slate] = new(0.3f, 0.3f, 0.3f),
            }),
            ["NW12 Nuclear Reactor Lab"] = ("NamedReactorLab", new()
            {
                [ArtSlot.Brick] = new(0.67f, 0.54f, 0.34f), [ArtSlot.Brownstone] = new(0.66f, 0.32f, 0.2f), [ArtSlot.White] = new(0.86f, 0.88f, 0.88f), [ArtSlot.Stone] = new(0.56f, 0.53f, 0.47f), [ArtSlot.Trim] = new(0.22f, 0.18f, 0.13f), [ArtSlot.Accent] = new(0.24f, 0.19f, 0.13f), [ArtSlot.Door] = new(0.27f, 0.23f, 0.17f), [ArtSlot.Glass] = new(0.2f, 0.22f, 0.22f), [ArtSlot.Slate] = new(0.35f, 0.35f, 0.35f),
            }),
            ["700 Technology Square"] = ("NamedLimestoneOffices", new()
            {
                [ArtSlot.Stone] = new(0.76f, 0.73f, 0.66f), [ArtSlot.Glass] = new(0.25f, 0.42f, 0.43f), [ArtSlot.Sash] = new(0.52f, 0.56f, 0.56f), [ArtSlot.Metal] = new(0.58f, 0.6f, 0.62f), [ArtSlot.Slate] = new(0.4f, 0.4f, 0.4f),
            }),
            ["JFK Apartments"] = ("NamedJfkApartments", new()
            {
                [ArtSlot.Paint] = new(0.82f, 0.75f, 0.6f), [ArtSlot.Siding] = new(0.36f, 0.42f, 0.5f), [ArtSlot.Sash] = new(0.2f, 0.24f, 0.25f), [ArtSlot.White] = new(0.86f, 0.82f, 0.7f), [ArtSlot.Accent] = new(0.72f, 0.56f, 0.34f), [ArtSlot.Trim] = new(0.14f, 0.11f, 0.09f), [ArtSlot.Dark] = new(0.09f, 0.14f, 0.13f), [ArtSlot.Bark] = new(0.3f, 0.3f, 0.31f),
            }),
            ["Clinton Apartments"] = ("NamedClintonApartments", new()
            {
                [ArtSlot.Brick] = new(0.51f, 0.22f, 0.15f), [ArtSlot.Brownstone] = new(0.5f, 0.4f, 0.32f), [ArtSlot.White] = new(0.88f, 0.87f, 0.82f), [ArtSlot.Dark] = new(0.08f, 0.08f, 0.08f), [ArtSlot.Trim] = new(0.14f, 0.13f, 0.13f), [ArtSlot.Sash] = new(0.5f, 0.48f, 0.44f), [ArtSlot.Bark] = new(0.3f, 0.3f, 0.31f),
            }),
            ["Propect Apartments"] = ("NamedPropectApartments", new()
            {
                [ArtSlot.Brick] = new(0.47f, 0.21f, 0.15f), [ArtSlot.Brownstone] = new(0.46f, 0.37f, 0.3f), [ArtSlot.White] = new(0.86f, 0.85f, 0.8f), [ArtSlot.Dark] = new(0.08f, 0.08f, 0.08f), [ArtSlot.Trim] = new(0.13f, 0.12f, 0.12f), [ArtSlot.Sash] = new(0.5f, 0.48f, 0.44f), [ArtSlot.Bark] = new(0.3f, 0.3f, 0.31f),
            }),
            ["Maria Baldwin House"] = ("NamedBaldwinHouse", new()
            {
                [ArtSlot.Siding] = new(0.36f, 0.46f, 0.55f), [ArtSlot.White] = new(0.9f, 0.89f, 0.84f), [ArtSlot.Brick] = new(0.46f, 0.18f, 0.13f), [ArtSlot.Dark] = new(0.07f, 0.08f, 0.09f), [ArtSlot.Bark] = new(0.25f, 0.25f, 0.26f),
            }),
            ["Islamic Society of Boston"] = ("NamedIslamicSociety", new()
            {
                [ArtSlot.White] = new(0.84f, 0.84f, 0.8f), [ArtSlot.Accent] = new(0.13f, 0.28f, 0.5f), [ArtSlot.Metal] = new(0.39f, 0.48f, 0.6f), [ArtSlot.Siding] = new(0.85f, 0.82f, 0.68f), [ArtSlot.Sash] = new(0.55f, 0.57f, 0.56f), [ArtSlot.Dark] = new(0.1f, 0.1f, 0.11f), [ArtSlot.Bark] = new(0.3f, 0.3f, 0.31f),
            }),
            ["Temple Beth Shalom"] = ("NamedTempleBethShalom", new()
            {
                [ArtSlot.Brick] = new(0.74f, 0.6f, 0.38f), [ArtSlot.Stone] = new(0.8f, 0.74f, 0.6f), [ArtSlot.Brownstone] = new(0.6f, 0.46f, 0.3f), [ArtSlot.Sash] = new(0.68f, 0.64f, 0.52f), [ArtSlot.Door] = new(0.22f, 0.09f, 0.07f), [ArtSlot.Bark] = new(0.3f, 0.3f, 0.31f),
            }),
            ["Cambridge Fire Department"] = ("NamedFireStation", new()
            {
                [ArtSlot.Brick] = new(0.55f, 0.21f, 0.15f), [ArtSlot.Stone] = new(0.8f, 0.74f, 0.6f), [ArtSlot.Door] = new(0.2f, 0.15f, 0.13f), [ArtSlot.Red] = new(0.72f, 0.2f, 0.08f), [ArtSlot.White] = new(0.84f, 0.81f, 0.72f), [ArtSlot.Sash] = new(0.2f, 0.18f, 0.15f), [ArtSlot.Metal] = new(0.2f, 0.17f, 0.15f), [ArtSlot.Dark] = new(0.07f, 0.06f, 0.06f), [ArtSlot.Bark] = new(0.3f, 0.3f, 0.31f),
            }),
            ["First Reformed Presbyterian Church"] = ("NamedReformedChurch", new()
            {
                [ArtSlot.Siding] = new(0.72f, 0.52f, 0.26f), [ArtSlot.Accent] = new(0.85f, 0.72f, 0.46f), [ArtSlot.Stone] = new(0.42f, 0.4f, 0.37f), [ArtSlot.Door] = new(0.12f, 0.17f, 0.25f), [ArtSlot.Slate] = new(0.24f, 0.22f, 0.22f), [ArtSlot.White] = new(0.86f, 0.84f, 0.76f),
            }),
            ["Massachusetts Avenue Baptist Church"] = ("NamedBaptistChurch", new()
            {
                [ArtSlot.Brick] = new(0.47f, 0.18f, 0.13f), [ArtSlot.Stone] = new(0.6f, 0.55f, 0.47f), [ArtSlot.Red] = new(0.65f, 0.07f, 0.07f), [ArtSlot.Slate] = new(0.22f, 0.23f, 0.25f), [ArtSlot.Sash] = new(0.3f, 0.25f, 0.2f), [ArtSlot.Trim] = new(0.17f, 0.11f, 0.09f), [ArtSlot.Dark] = new(0.07f, 0.06f, 0.06f), [ArtSlot.Bark] = new(0.3f, 0.3f, 0.31f),
            }),
            ["Whole Foods Market"] = ("NamedGrocery", new()
            {
                [ArtSlot.Brick] = new(0.52f, 0.22f, 0.15f), [ArtSlot.Stone] = new(0.72f, 0.7f, 0.63f), [ArtSlot.Brownstone] = new(0.76f, 0.6f, 0.37f), [ArtSlot.Trim] = new(0.15f, 0.16f, 0.18f), [ArtSlot.Accent] = new(0.22f, 0.25f, 0.27f), [ArtSlot.White] = new(0.72f, 0.76f, 0.76f), [ArtSlot.Dark] = new(0.07f, 0.07f, 0.07f), [ArtSlot.Glass] = new(0.22f, 0.24f, 0.22f), [ArtSlot.Paint] = new(0.48f, 0.46f, 0.4f), [ArtSlot.Bark] = new(0.3f, 0.3f, 0.31f),
            }),
            // Red brick, brownstone, banded slate and a grey-green spire with verdigris hips.
            ["First Baptist Church"] = ("NamedCentralSquareChurch", new()
            {
                [ArtSlot.Brick] = new(0.55f, 0.2f, 0.14f), [ArtSlot.Brownstone] = new(0.43f, 0.2f, 0.15f), [ArtSlot.Stone] = new(0.6f, 0.53f, 0.47f),
                [ArtSlot.Slate] = new(0.37f, 0.4f, 0.41f), [ArtSlot.Accent] = new(0.46f, 0.3f, 0.28f), [ArtSlot.Paint] = new(0.36f, 0.45f, 0.4f),
                [ArtSlot.Metal] = new(0.36f, 0.6f, 0.48f), [ArtSlot.Trim] = new(0.17f, 0.12f, 0.1f), [ArtSlot.Door] = new(0.32f, 0.22f, 0.13f),
                [ArtSlot.Sash] = new(0.42f, 0.38f, 0.33f), [ArtSlot.Glass] = new(0.11f, 0.13f, 0.17f), [ArtSlot.Leaf] = new(0.16f, 0.28f, 0.12f),
            }),
            // Grey panels on a tan base, red under the windows.
            ["Frank J. Manning Apartments"] = ("NamedManningTower", new() { [ArtSlot.Siding] = new(0.72f, 0.62f, 0.48f), [ArtSlot.Trim] = new(0.44f, 0.35f, 0.28f), [ArtSlot.Paint] = new(0.64f, 0.62f, 0.6f), [ArtSlot.Accent] = new(0.47f, 0.44f, 0.43f), [ArtSlot.White] = new(0.76f, 0.75f, 0.73f), [ArtSlot.Metal] = new(0.21f, 0.22f, 0.24f), [ArtSlot.Red] = new(0.56f, 0.16f, 0.13f), [ArtSlot.Glass] = new(0.2f, 0.3f, 0.36f) }),
            // Red brick and grey block, dark window frames.
            ["Church Corner Apartments"] = ("NamedCornerApartments", new() { [ArtSlot.Brick] = new(0.62f, 0.29f, 0.2f), [ArtSlot.Stone] = new(0.66f, 0.65f, 0.63f), [ArtSlot.Trim] = new(0.24f, 0.23f, 0.23f), [ArtSlot.Accent] = new(0.5f, 0.2f, 0.14f), [ArtSlot.Dark] = new(0.08f, 0.09f, 0.1f), [ArtSlot.Slate] = new(0.35f, 0.35f, 0.36f) }),
            // Buff brick, limestone, grey granite and black iron.
            ["Alice K. Wolf Center"] = ("NamedGreenStreetOffices", new() { [ArtSlot.Brick] = new(0.76f, 0.68f, 0.53f), [ArtSlot.Stone] = new(0.76f, 0.73f, 0.66f), [ArtSlot.Brownstone] = new(0.48f, 0.47f, 0.46f), [ArtSlot.White] = new(0.84f, 0.83f, 0.79f), [ArtSlot.Slate] = new(0.35f, 0.35f, 0.36f) }),
            // Concrete, painted grey, violet, red and orange.
            ["Green Street Garage"] = ("NamedGreenStreetGarage", new() { [ArtSlot.Paint] = new(0.62f, 0.61f, 0.58f), [ArtSlot.Trim] = new(0.42f, 0.44f, 0.47f), [ArtSlot.Accent] = new(0.33f, 0.2f, 0.52f), [ArtSlot.Red] = new(0.8f, 0.25f, 0.18f), [ArtSlot.Leaf] = new(0.93f, 0.56f, 0.14f), [ArtSlot.Metal] = new(0.24f, 0.25f, 0.27f), [ArtSlot.White] = new(0.82f, 0.82f, 0.82f), [ArtSlot.Slate] = new(0.3f, 0.3f, 0.31f) }),
            // Dark red mill brick, stone sills and green-black sashes.
            ["Kennedy Biscuit Lofts"] = ("NamedBiscuitWorks", new() { [ArtSlot.Brick] = new(0.52f, 0.24f, 0.18f), [ArtSlot.Accent] = new(0.4f, 0.17f, 0.13f), [ArtSlot.Stone] = new(0.66f, 0.62f, 0.56f), [ArtSlot.Sash] = new(0.17f, 0.21f, 0.19f), [ArtSlot.Trim] = new(0.24f, 0.2f, 0.19f), [ArtSlot.Slate] = new(0.3f, 0.3f, 0.31f) }),
            // Two greens of tile, pale metal frames and blue glass.
            ["Loft23"] = ("NamedGreenTileLofts", new() { [ArtSlot.Paint] = new(0.33f, 0.46f, 0.4f), [ArtSlot.Accent] = new(0.25f, 0.38f, 0.34f), [ArtSlot.Metal] = new(0.62f, 0.66f, 0.66f), [ArtSlot.Trim] = new(0.2f, 0.27f, 0.25f), [ArtSlot.Glass] = new(0.24f, 0.36f, 0.44f), [ArtSlot.Door] = new(0.33f, 0.2f, 0.16f), [ArtSlot.Slate] = new(0.33f, 0.33f, 0.34f) }),
            // Red brick, pale stone, white woodwork, and violet and orange paint.
            ["#1098003654"] = ("CornerBrickApartments", new() { [ArtSlot.Brick] = new(0.52f, 0.22f, 0.16f), [ArtSlot.Stone] = new(0.76f, 0.73f, 0.66f), [ArtSlot.Trim] = new(0.82f, 0.80f, 0.74f), [ArtSlot.Sash] = new(0.85f, 0.84f, 0.80f), [ArtSlot.Paint] = new(0.22f, 0.18f, 0.55f), [ArtSlot.Accent] = new(0.92f, 0.45f, 0.12f), [ArtSlot.Slate] = new(0.30f, 0.30f, 0.31f) }),
            // Pale grey clapboard, white trim, timber porches and black rails.
            ["#29802646"] = ("CornerClapboardHouse", new() { [ArtSlot.Siding] = new(0.72f, 0.72f, 0.68f), [ArtSlot.Accent] = new(0.46f, 0.48f, 0.47f), [ArtSlot.Sash] = new(0.90f, 0.90f, 0.87f), [ArtSlot.Stone] = new(0.62f, 0.60f, 0.56f), [ArtSlot.Door] = new(0.42f, 0.25f, 0.14f), [ArtSlot.Metal] = new(0.08f, 0.08f, 0.09f), [ArtSlot.Slate] = new(0.30f, 0.30f, 0.31f) }),
            // Tan and red brick with dark red-brown sashes.
            ["#29681575"] = ("CornerPatternedBrick", new() { [ArtSlot.Brick] = new(0.72f, 0.56f, 0.38f), [ArtSlot.Brownstone] = new(0.62f, 0.27f, 0.18f), [ArtSlot.Trim] = new(0.25f, 0.08f, 0.07f), [ArtSlot.Slate] = new(0.33f, 0.33f, 0.34f), [ArtSlot.Dark] = new(0.07f, 0.06f, 0.06f) }),
            // Red brick, grey-buff stone and red-brown doors.
            ["#29940501"] = ("CornerArchedBrick", new() { [ArtSlot.Brick] = new(0.55f, 0.23f, 0.17f), [ArtSlot.Stone] = new(0.66f, 0.62f, 0.53f), [ArtSlot.Sash] = new(0.30f, 0.38f, 0.36f), [ArtSlot.Door] = new(0.42f, 0.16f, 0.11f), [ArtSlot.Slate] = new(0.30f, 0.30f, 0.31f) }),
            // Red brick, white woodwork and a pale stone band.
            ["#1007901724"] = ("CornerWalkUpApartments", new() { [ArtSlot.Brick] = new(0.57f, 0.25f, 0.17f), [ArtSlot.Stone] = new(0.72f, 0.68f, 0.60f), [ArtSlot.White] = new(0.82f, 0.82f, 0.79f), [ArtSlot.Sash] = new(0.90f, 0.90f, 0.87f), [ArtSlot.Trim] = new(0.80f, 0.80f, 0.76f), [ArtSlot.Door] = new(0.10f, 0.20f, 0.18f), [ArtSlot.Metal] = new(0.08f, 0.08f, 0.09f), [ArtSlot.Slate] = new(0.30f, 0.30f, 0.31f) }),
            // Dark red brick, black metal frames and blank boards.
            ["#29640038"] = ("CornerBrickOffices", new() { [ArtSlot.Brick] = new(0.50f, 0.20f, 0.15f), [ArtSlot.Accent] = new(0.38f, 0.15f, 0.12f), [ArtSlot.Metal] = new(0.16f, 0.16f, 0.17f), [ArtSlot.Stone] = new(0.55f, 0.50f, 0.45f), [ArtSlot.Paint] = new(0.16f, 0.20f, 0.26f), [ArtSlot.White] = new(0.88f, 0.86f, 0.80f), [ArtSlot.Slate] = new(0.30f, 0.30f, 0.31f) }),
            // A white canopy with a blue-green stripe, and a sandy shop.
            ["#29746763"] = ("CornerFillingStation", new() { [ArtSlot.White] = new(0.90f, 0.90f, 0.88f), [ArtSlot.Accent] = new(0.10f, 0.45f, 0.50f), [ArtSlot.Trim] = new(0.15f, 0.25f, 0.35f), [ArtSlot.Paint] = new(0.74f, 0.66f, 0.52f), [ArtSlot.Metal] = new(0.30f, 0.31f, 0.33f), [ArtSlot.Sash] = new(0.82f, 0.82f, 0.80f), [ArtSlot.Stone] = new(0.60f, 0.59f, 0.56f), [ArtSlot.Slate] = new(0.33f, 0.33f, 0.34f), [ArtSlot.Dark] = new(0.07f, 0.07f, 0.08f) }),
            ["#29934964"] = ("CornerClapboardFlatsHampshire", new() { [ArtSlot.Siding] = new(0.76f, 0.76f, 0.68f), [ArtSlot.Paint] = new(0.78f, 0.77f, 0.72f), [ArtSlot.Trim] = new(0.5f, 0.52f, 0.47f), [ArtSlot.White] = new(0.8f, 0.81f, 0.76f), [ArtSlot.Glass] = new(0.16f, 0.2f, 0.23f) }),
            ["#29828254"] = ("CornerRoundedBrickHampshire", new() { [ArtSlot.Brick] = new(0.52f, 0.2f, 0.14f), [ArtSlot.Trim] = new(0.09f, 0.13f, 0.11f), [ArtSlot.Accent] = new(0.05f, 0.3f, 0.68f), [ArtSlot.Red] = new(0.6f, 0.28f, 0.32f), [ArtSlot.Stone] = new(0.78f, 0.74f, 0.66f), [ArtSlot.Sash] = new(0.16f, 0.17f, 0.17f), [ArtSlot.Metal] = new(0.22f, 0.24f, 0.23f) }),
            ["#1232544154"] = ("CornerBrickShopsCambridge", new() { [ArtSlot.Brick] = new(0.52f, 0.21f, 0.14f), [ArtSlot.Brownstone] = new(0.45f, 0.29f, 0.21f), [ArtSlot.Paint] = new(0.42f, 0.44f, 0.34f), [ArtSlot.Accent] = new(0.82f, 0.68f, 0.36f), [ArtSlot.Red] = new(0.62f, 0.14f, 0.08f), [ArtSlot.Trim] = new(0.11f, 0.09f, 0.08f), [ArtSlot.Stone] = new(0.76f, 0.72f, 0.64f) }),
            ["#835584042"] = ("CornerBowedFlatsBroadway", new() { [ArtSlot.Siding] = new(0.82f, 0.79f, 0.7f), [ArtSlot.Brick] = new(0.54f, 0.22f, 0.15f), [ArtSlot.Accent] = new(0.04f, 0.23f, 0.16f), [ArtSlot.Slate] = new(0.14f, 0.16f, 0.2f), [ArtSlot.White] = new(0.9f, 0.9f, 0.86f) }),
            ["#29564146"] = ("CornerClapboardShopColumbia", new() { [ArtSlot.Siding] = new(0.58f, 0.63f, 0.7f), [ArtSlot.Paint] = new(0.86f, 0.8f, 0.62f), [ArtSlot.White] = new(0.88f, 0.88f, 0.84f), [ArtSlot.Red] = new(0.66f, 0.2f, 0.13f), [ArtSlot.Door] = new(0.8f, 0.8f, 0.76f), [ArtSlot.Slate] = new(0.24f, 0.25f, 0.28f) }),
            ["#1007901730"] = ("CornerTurretApartmentsHarvard", new() { [ArtSlot.Brick] = new(0.47f, 0.16f, 0.12f), [ArtSlot.Brownstone] = new(0.76f, 0.68f, 0.53f), [ArtSlot.Stone] = new(0.6f, 0.56f, 0.5f), [ArtSlot.Metal] = new(0.17f, 0.29f, 0.22f), [ArtSlot.Trim] = new(0.1f, 0.13f, 0.11f), [ArtSlot.Door] = new(0.2f, 0.12f, 0.08f) }),
            ["#29639643"] = ("CornerMansardHouseInman", new() { [ArtSlot.Siding] = new(0.08f, 0.14f, 0.27f), [ArtSlot.White] = new(0.9f, 0.9f, 0.86f), [ArtSlot.Trim] = new(0.12f, 0.13f, 0.15f), [ArtSlot.Brick] = new(0.5f, 0.25f, 0.18f), [ArtSlot.Slate] = new(0.2f, 0.21f, 0.24f), [ArtSlot.Door] = new(0.3f, 0.14f, 0.08f) }),
            // Pale panels, terracotta fins and timber.
            ["#1316975911"] = ("KendallLabBuilding", new()
            {
                [ArtSlot.White] = new(0.85f, 0.86f, 0.85f), [ArtSlot.Paint] = new(0.62f, 0.63f, 0.63f), [ArtSlot.Accent] = new(0.72f, 0.43f, 0.22f),
                [ArtSlot.Trim] = new(0.55f, 0.33f, 0.18f), [ArtSlot.Door] = new(0.62f, 0.34f, 0.15f), [ArtSlot.Glass] = new(0.17f, 0.28f, 0.34f),
                [ArtSlot.Metal] = new(0.28f, 0.3f, 0.32f), [ArtSlot.Sash] = new(0.75f, 0.77f, 0.77f), [ArtSlot.Gilt] = new(0.86f, 0.66f, 0.2f),
                [ArtSlot.Red] = new(0.66f, 0.2f, 0.22f), [ArtSlot.Leaf] = new(0.22f, 0.38f, 0.2f),
            }),
            ["One Kendall Square Garage"] = ("KendallGarage", new()
            {
                [ArtSlot.White] = new(0.82f, 0.83f, 0.84f), [ArtSlot.Paint] = new(0.66f, 0.68f, 0.7f), [ArtSlot.Accent] = new(0.5f, 0.52f, 0.55f),
                [ArtSlot.Metal] = new(0.5f, 0.53f, 0.55f), [ArtSlot.Siding] = new(0.72f, 0.72f, 0.7f), [ArtSlot.Brick] = new(0.6f, 0.27f, 0.2f),
                [ArtSlot.Brownstone] = new(0.72f, 0.63f, 0.47f), [ArtSlot.Glass] = new(0.28f, 0.4f, 0.46f), [ArtSlot.Door] = new(0.1f, 0.2f, 0.5f),
                [ArtSlot.Red] = new(0.75f, 0.6f, 0.15f),
            }),
            ["399 Binney"] = ("KendallBinney399", new()
            {
                [ArtSlot.Siding] = new(0.76f, 0.66f, 0.5f), [ArtSlot.Paint] = new(0.52f, 0.46f, 0.37f), [ArtSlot.White] = new(0.82f, 0.83f, 0.82f),
                [ArtSlot.Metal] = new(0.42f, 0.44f, 0.46f), [ArtSlot.Glass] = new(0.2f, 0.3f, 0.34f), [ArtSlot.Door] = new(0.6f, 0.33f, 0.16f),
                [ArtSlot.Slate] = new(0.4f, 0.41f, 0.43f),
            }),
            // One Kendall Square: painted concrete with dark green steel windows.
            ["500"] = ("KendallMill500", new() { [ArtSlot.Paint] = new(0.87f, 0.87f, 0.85f), [ArtSlot.White] = new(0.7f, 0.7f, 0.68f), [ArtSlot.Sash] = new(0.08f, 0.12f, 0.11f), [ArtSlot.Glass] = new(0.26f, 0.4f, 0.39f), [ArtSlot.Chrome] = new(0.34f, 0.34f, 0.34f), [ArtSlot.Metal] = new(0.6f, 0.62f, 0.64f), [ArtSlot.Door] = new(0.1f, 0.11f, 0.12f) }),
            ["600"] = ("KendallMill600", new() { [ArtSlot.Paint] = new(0.87f, 0.87f, 0.85f), [ArtSlot.White] = new(0.7f, 0.7f, 0.68f), [ArtSlot.Sash] = new(0.08f, 0.12f, 0.11f), [ArtSlot.Glass] = new(0.26f, 0.4f, 0.39f), [ArtSlot.Chrome] = new(0.34f, 0.34f, 0.34f), [ArtSlot.Metal] = new(0.6f, 0.62f, 0.64f), [ArtSlot.Trim] = new(0.74f, 0.75f, 0.75f), [ArtSlot.Accent] = new(0.08f, 0.085f, 0.09f), [ArtSlot.Gilt] = new(0.85f, 0.65f, 0.08f) }),
            ["700"] = ("KendallMill700", new() { [ArtSlot.Paint] = new(0.87f, 0.87f, 0.85f), [ArtSlot.White] = new(0.7f, 0.7f, 0.68f), [ArtSlot.Sash] = new(0.08f, 0.12f, 0.11f), [ArtSlot.Glass] = new(0.26f, 0.4f, 0.39f), [ArtSlot.Chrome] = new(0.34f, 0.34f, 0.34f), [ArtSlot.Metal] = new(0.6f, 0.62f, 0.64f), [ArtSlot.Accent] = new(0.08f, 0.085f, 0.09f), [ArtSlot.Gilt] = new(0.85f, 0.65f, 0.08f), [ArtSlot.Stone] = new(0.6f, 0.6f, 0.58f) }),
            ["1400"] = ("KendallMill1400", new() { [ArtSlot.Paint] = new(0.85f, 0.85f, 0.81f), [ArtSlot.White] = new(0.7f, 0.7f, 0.68f), [ArtSlot.Sash] = new(0.08f, 0.12f, 0.11f), [ArtSlot.Glass] = new(0.26f, 0.4f, 0.39f), [ArtSlot.Chrome] = new(0.34f, 0.34f, 0.34f), [ArtSlot.Metal] = new(0.6f, 0.62f, 0.64f), [ArtSlot.Door] = new(0.34f, 0.17f, 0.09f) }),
            // Red brick, granite, pale new panes and blue glass by the railway.
            ["W41 Metropolitan Storage Warehouse"] = ("KendallStorageWarehouse", new()
            {
                [ArtSlot.Brick] = new(0.54f, 0.23f, 0.17f), [ArtSlot.Brownstone] = new(0.43f, 0.22f, 0.17f), [ArtSlot.Stone] = new(0.68f, 0.63f, 0.55f),
                [ArtSlot.White] = new(0.52f, 0.6f, 0.68f), [ArtSlot.Gilt] = new(0.24f, 0.38f, 0.58f), [ArtSlot.Metal] = new(0.12f, 0.12f, 0.13f),
            }),
            // Red mill brick, darker arch heads, stone sills, black sashes and green standing-seam caps.
            ["100"] = ("KendallMill100", new() { [ArtSlot.Glass] = new(0.19f, 0.26f, 0.31f), [ArtSlot.Brick] = new(0.54f, 0.22f, 0.15f), [ArtSlot.Accent] = new(0.42f, 0.16f, 0.11f), [ArtSlot.Stone] = new(0.64f, 0.6f, 0.54f), [ArtSlot.Sash] = new(0.07f, 0.08f, 0.08f), [ArtSlot.Trim] = new(0.14f, 0.16f, 0.15f), [ArtSlot.Metal] = new(0.3f, 0.47f, 0.39f), [ArtSlot.Slate] = new(0.3f, 0.3f, 0.31f), [ArtSlot.White] = new(0.72f, 0.72f, 0.7f) }),
            ["200"] = ("KendallMill200", new() { [ArtSlot.Glass] = new(0.19f, 0.26f, 0.31f), [ArtSlot.Brick] = new(0.52f, 0.21f, 0.15f), [ArtSlot.Accent] = new(0.4f, 0.15f, 0.11f), [ArtSlot.Stone] = new(0.64f, 0.6f, 0.54f), [ArtSlot.Sash] = new(0.06f, 0.07f, 0.07f), [ArtSlot.Trim] = new(0.14f, 0.2f, 0.17f), [ArtSlot.Metal] = new(0.34f, 0.52f, 0.43f), [ArtSlot.Slate] = new(0.3f, 0.3f, 0.31f), [ArtSlot.White] = new(0.72f, 0.72f, 0.7f) }),
            // White-painted concrete with dark grey frames.
            ["300"] = ("KendallMill300", new() { [ArtSlot.Paint] = new(0.76f, 0.77f, 0.76f), [ArtSlot.White] = new(0.85f, 0.85f, 0.84f), [ArtSlot.Sash] = new(0.18f, 0.2f, 0.21f), [ArtSlot.Glass] = new(0.2f, 0.27f, 0.31f), [ArtSlot.Trim] = new(0.16f, 0.17f, 0.18f), [ArtSlot.Metal] = new(0.5f, 0.52f, 0.54f), [ArtSlot.Slate] = new(0.42f, 0.42f, 0.42f) }),
            // Black ribbed metal, pale dock walls, red steel and yellow rails.
            ["400"] = ("KendallMill400", new() { [ArtSlot.Trim] = new(0.09f, 0.095f, 0.1f), [ArtSlot.Dark] = new(0.04f, 0.04f, 0.045f), [ArtSlot.Paint] = new(0.42f, 0.42f, 0.4f), [ArtSlot.Stone] = new(0.42f, 0.41f, 0.39f), [ArtSlot.Red] = new(0.4f, 0.13f, 0.09f), [ArtSlot.Accent] = new(0.9f, 0.7f, 0.08f), [ArtSlot.Metal] = new(0.36f, 0.37f, 0.38f), [ArtSlot.Slate] = new(0.25f, 0.25f, 0.26f) }),
        };

        /// How a building is listed here, if it is: by its name on the map, or, having none, by "#" and its
        /// number there.
        public static string Key(string name, long id) => !string.IsNullOrEmpty(name) && Known.ContainsKey(name) ? name : Known.ContainsKey("#" + id) ? "#" + id : null;

        public static void Show(Transform town, Vector3 at, string name)
        {
            if (Props.Unseen) return;
            var (asset, colours) = Known[name];
            Color Of(ArtSlot slot) => colours.TryGetValue(slot, out var own) ? own : Usual.TryGetValue(slot, out var usual) ? usual : new Color(0.07f, 0.07f, 0.08f);
            var model = Resources.Load<ModelAsset>($"Art/Landmarks/{asset}").Place(town, slot => slot switch
            {
                ArtSlot.Brick => Walls.Of(Of(slot), Walls.Style.Brick, Walls.Face.Plain),
                ArtSlot.Stone or ArtSlot.Brownstone => Walls.Of(Of(slot), Walls.Style.Stone, Walls.Face.Plain),
                // Saint Paul's boards were drawn in the paint slot, with UVs counted in metres.
                ArtSlot.Paint when asset == "SaintPaul" => Walls.Of(Of(slot), Walls.Style.Siding, Walls.Face.Plain, new Vector2(1 / Walls.Bay, 1 / Walls.Storey)),
                ArtSlot.Siding => Walls.Of(Of(slot), Walls.Style.Siding, Walls.Face.Plain),
                ArtSlot.Slate => Walls.Ground(Of(slot), Walls.Surface.Shingle, Vector2.one),
                ArtSlot.Glass => Build.Paint(Of(slot), Finish.Window),
                ArtSlot.Trim => Build.Paint(Of(slot), Finish.Matte),
                ArtSlot.Gilt => Build.Paint(Of(slot), Finish.Chrome),
                ArtSlot.Lens => Build.Paint(Of(slot), Finish.Glow),
                _ => Build.Paint(Of(slot), Finish.Satin),
            });
            model.transform.localPosition = at;
        }
    }
}
