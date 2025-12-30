//Author: SmallHedge
//Version: V2.0
//Date: 22/10/25
//Purpose: Stores input data
using UnityEngine;

namespace SmallHedge.Boundaries
{
    public static class InputHelper
    {
        public static int NearestHandle = -1;
        public static bool ClickedAway = false;
        public static Vector2 EnterMousePosition = Vector2.zero;
        public static Vector2 ExitMousePosition = Vector2.zero;
        public static bool MouseReleased = false;
        public static bool MouseHeld = false;
        public static readonly double doubleClickConfirmationInterval = 0.3;
        public static double lastClickTime = 0.0;
        public static int lastClickedHandle = -1;
        public static Vector2 firstClickMousePosition;
    }
}