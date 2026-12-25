using System;
using UnityEngine;

namespace MikuAssistant.Behaviour
{
    public class AvatarTimeController : MonoBehaviour
    {
        public enum Period { Madrugada, Manha, Tarde, Noite }
        public static Period At(DateTime local) => (Period)(local.Hour / 6);
        public Period Current => At(DateTime.Now);
        public float Activity => Current switch
        {
            Period.Madrugada => 0.7f,
            Period.Manha => 1.1f,
            Period.Noite => 0.85f,
            _ => 1f
        };
    }
}
