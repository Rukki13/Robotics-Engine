using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class StatusLedStrip : LedStripInterface {

    public bool blinkRight;
    public bool blinkLeft;
    public Color statusColor0;
    public Color statusColor1;
    public bool shutdown;
    public bool batteryLow;
    public bool showChargeProgress;
    public float chargeProgress;
    public bool emergencyStop;
    public bool warningLight;

    private int blinkIndex = 0;
    private void Update() {
        //statusColor0 = Color.HSVToRGB(Random.value, Random.value, Random.value);
        //statusColor1 = Color.HSVToRGB(Random.value, Random.value, Random.value);
    }
    bool pingpong;
    public bool showChargeAlways;
    public float charge;

    System.Diagnostics.Stopwatch timer = new System.Diagnostics.Stopwatch();
    protected void UpdateColors() {
        statusColor1 = statusColor0;

        if (emergencyStop) {
            if(timer.ElapsedMilliseconds > 500) {
                for (int i = 0; i < colors.Length; i++) {
                    colors[i] = Color.red;
                }
               
            }

        } else {
            timer.Restart();
            if (batteryLow) {

                for (int i = 0; i < colors.Length; i++) {
                    colors[i] = Color.Lerp(Color.red, new Color(0, 0, 0), Mathf.Sin((float)System.DateTime.Now.TimeOfDay.TotalSeconds * 4) > 0 ? 1 : 0);
                }


            } else {

                if (shutdown) {
                    for (int i = 0; i < colors.Length; i++) {
                        colors[i] = Color.Lerp(Color.red, new Color(0.5f, 0.125f, 0), Mathf.Sin(i * 0.1f + (float)System.DateTime.Now.TimeOfDay.TotalSeconds * 2) * 0.5f + 0.5f);
                    }

                } else {


                    if (showChargeProgress) {
                        Color chargeColor = Color.Lerp(Color.Lerp(Color.red, Color.yellow, Mathf.Clamp01(chargeProgress * 3)), Color.green, Mathf.Clamp01(chargeProgress * 3 - 1));
                        int ledProgress = Mathf.Max(2, (Mathf.RoundToInt(Mathf.Clamp01(chargeProgress) * (colors.Length))));

                        for (int i = 0; i < colors.Length; i++) {
                            if (i < ledProgress) {

                                if (i == ledProgress - 1) {
                                    colors[i] = Color.Lerp(Color.black, Color.white, Mathf.Clamp01((Mathf.Sin(i * 0.1f - (float)System.DateTime.Now.TimeOfDay.TotalSeconds * 2 - Mathf.PI * 0.125f) * 0.5f + 0.5f)));
                                } else {
                                    float borderFade = 1;// Mathf.Clamp01(Mathf.Min(Mathf.Clamp01((i - 1) / 5.0f), (ledProgress - i) / 5.0f));
                                    colors[i] = Color.Lerp(Color.white, chargeColor * borderFade, Mathf.Clamp01((Mathf.Sin(i * 0.1f - (float)System.DateTime.Now.TimeOfDay.TotalSeconds * 2) * 0.5f + 0.5f) + 0.8f));
                                }
                            } else {
                                colors[i] = Color.black;// pingpong ? Color.black : Color.green;
                            }
                        }
                        pingpong = !pingpong;
                        //Color chargeColor = Color.Lerp(Color.Lerp(Color.red, Color.yellow, Mathf.Clamp01(chargeProgress * 3)), Color.green, Mathf.Clamp01(chargeProgress * 3 - 1));
                        //int ledProgress = Mathf.Max(2, (Mathf.RoundToInt(Mathf.Clamp01(chargeProgress) * (colors.Length / 2))));
                        //
                        //for (int i = 0; i < colors.Length / 2; i++) {
                        //    if (i < ledProgress) {
                        //
                        //        if (i == ledProgress - 1) {
                        //            //colors[i] = Color.white * (Mathf.Sin((float)System.DateTime.Now.TimeOfDay.TotalSeconds * Mathf.PI * 2) * 0.5f + 0.5f);
                        //            //colors[colors.Length - 1 - i] = Color.white * (Mathf.Sin((float)System.DateTime.Now.TimeOfDay.TotalSeconds * Mathf.PI * 2) * 0.5f + 0.5f);
                        //            colors[i] = Color.Lerp(Color.black, Color.white, Mathf.Clamp01((Mathf.Sin(i * 0.1f - (float)System.DateTime.Now.TimeOfDay.TotalSeconds * 2 - Mathf.PI * 0.125f) * 0.5f + 0.5f)));
                        //            colors[colors.Length - 1 - i] = Color.Lerp(Color.black, Color.white, Mathf.Clamp01((Mathf.Sin(i * 0.1f - (float)System.DateTime.Now.TimeOfDay.TotalSeconds * 2 - Mathf.PI * 0.125f) * 0.5f + 0.5f)));
                        //        } else {
                        //            float borderFade = 1;// Mathf.Clamp01(Mathf.Min(Mathf.Clamp01((i - 1) / 5.0f), (ledProgress - i) / 5.0f));
                        //            colors[i] = Color.Lerp(Color.white, chargeColor * borderFade, Mathf.Clamp01((Mathf.Sin(i * 0.1f - (float)System.DateTime.Now.TimeOfDay.TotalSeconds * 2) * 0.5f + 0.5f) + 0.8f));
                        //            colors[colors.Length - 1 - i] = Color.Lerp(Color.white, chargeColor * borderFade, Mathf.Clamp01((Mathf.Sin(i * 0.1f - (float)System.DateTime.Now.TimeOfDay.TotalSeconds * 2) * 0.5f + 0.5f) + 0.8f));
                        //        }
                        //    } else {
                        //
                        //        colors[i] = Color.black;// pingpong ? Color.black : Color.green;
                        //        colors[colors.Length - 1 - i] = Color.black;// pingpong ? Color.black : Color.green;
                        //
                        //    }
                        //}
                        //pingpong = !pingpong;


                    } else {
                        for (int i = 0; i < colors.Length; i++) {
                            colors[i] = Color.Lerp(statusColor0, statusColor1, Mathf.Sin(i * 0.3f + (float)System.DateTime.Now.TimeOfDay.TotalSeconds * 2) * 0.5f + 0.5f);
                        }

                        if (warningLight) {
                            for (int i = 0; i < 6; i++) {
                                if (DateTime.Now.TimeOfDay.TotalSeconds % 2 > 1) {
                                    colors[5 - i] = new Color(1, 0.5f, 0);
                                    colors[colors.Length - 1 - 5 + i] = new Color(1, 0.5f, 0);
                                }
                            }
                        } else {
                            if (blinkLeft || blinkRight) {
                                for (int i = 0; i < blinkIndex - 3 && i < 6; i++) {
                                    if (blinkRight) {
                                        colors[5 - i] = new Color(1, 0.5f, 0);
                                    }
                                    if (blinkLeft) {
                                        colors[colors.Length - 1 - 5 + i] = new Color(1, 0.5f, 0);
                                    }
                                }
                                blinkIndex = (blinkIndex + 1) % 15;
                            } else {
                                blinkIndex = 0;
                            }
                        }


                        //for (int i = 0; i < colors.Length; i++) {
                        //    colors[i] = Color.Lerp(statusColor0, statusColor1, Mathf.Sin(i * 0.3f + (float)System.DateTime.Now.TimeOfDay.TotalSeconds * 2) * 0.5f + 0.5f);
                        //}
                        //
                        //if (blinkLeft || blinkRight) {
                        //    for (int i = 0; i < blinkIndex - 3 && i < 6; i++) {
                        //        if (blinkRight) {
                        //            colors[5 - i] = new Color(1, 0.5f, 0);
                        //            colors[(colors.Length - 1) - 6 + i] = new Color(1, 0.5f, 0);
                        //        }
                        //        if (blinkLeft) {
                        //            colors[(colors.Length / 2) - 1 - 6 + i] = new Color(1, 0.5f, 0);
                        //            colors[(colors.Length / 2) + 5 - i] = new Color(1, 0.5f, 0);
                        //        }
                        //    }
                        //    blinkIndex = (blinkIndex + 1) % 15;
                        //} else {
                        //    blinkIndex = 0;
                        //}
                    }


                    //Color[] mirrorColors = new Color[colors.Length / 2];
                    //for (int i = 0; i < mirrorColors.Length; i++) {
                    //    mirrorColors[i] = (((uint)i & 1) == 0) ? statusColor0 : statusColor1;
                    //}
                    //
                    //for (int i = 0; i < mirrorColors.Length; i++) {
                    //    colors[mirrorColors.Length + i] = colors[mirrorColors.Length - i - 1] = mirrorColors[i];
                    //}
                }

            }

        }
        if (showChargeAlways && !showChargeProgress && charge < 0.3f) {
            Color chargeColor = Color.Lerp(Color.Lerp(Color.red, Color.yellow, Mathf.Clamp01(charge * 3)), Color.green, Mathf.Clamp01(charge * 3 - 1));
            for (int i = -2; i <= 2; i++) {

                colors[(colors.Length / 2) + i] = (DateTime.Now.TimeOfDay.TotalSeconds * 3 ) % 2 > 1?  Color.white : Color.black;
            }
            colors[(colors.Length / 2) -3] = Color.black;
            colors[(colors.Length / 2) -2] = Color.black;
            colors[(colors.Length / 2) -1] = Color.black;
            colors[(colors.Length / 2) +2] = Color.black;
            colors[(colors.Length / 2) +3] = Color.black;
            colors[(colors.Length / 2) +4] = Color.black;

        }



    }
}
