using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PixelVN.UI
{
    /// <summary>열려 있는 창의 수. 창이 열려 있는 동안에는 키보드로 대사가 넘어가지 않게 한다.</summary>
    public static class Modal
    {
        public static int OpenCount;
        public static bool AnyOpen => OpenCount > 0;
    }
}
