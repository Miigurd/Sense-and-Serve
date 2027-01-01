using System;

namespace Kitchen.Cooking
{
    public static class StoveSounds
    {
        public const int Rate = 44100;
        const double Tau = 2 * Math.PI;

        // Short spring contact, separate from the pan knocks and cooking queue.
        public static float[] Detent(int step)
        {
            int start=step*Rate/34;
            var data=new float[start+Rate/40];
            var noise=new Random(32);
            for(int i=start;i<data.Length;i++)
            {
                double t=(i-start)/(double)Rate;
                data[i]=(float)((noise.NextDouble()-.5+.4*Math.Sin(Tau*1820*t))*Math.Exp(-210*t));
            }
            return data;
        }

        public static float[] Make(string name, bool right = false)
        {
            bool loop = name == "Sizzle";
            var noise = new Random(141);
            double lead = right ? .115 : 0;
            var data = new float[(int)(Rate * (lead + (name == "Knock" ? .11 : loop ? 3 : name == "Firm" ? .86 :
                name == "Crackle" ? .74 : name == "Burnt" ? .68 : .42))) ];
            double last = 0, burst = 0;
            for (int i = 0; i < data.Length; i++)
            {
                double t = i / (double)Rate;
                double white = noise.NextDouble() * 2 - 1;
                double hiss = (white - last) * .5;
                last = white;
                if (loop || name == "Crackle")
                {
                    if (noise.NextDouble() < (loop ? .002 : .004)) burst = noise.NextDouble();
                    burst *= .992;
                }
                double u = t - lead - .085;
                double x = loop ? 0 : .54 * Math.Sin(164 * Tau * t) * Math.Exp(-53 * t);
                if (right)
                {
                    double hit = t < lead ? t : t - lead;
                    x = .54 * Math.Sin(365 * Tau * hit) * Math.Exp(-53 * hit);
                }
                if (loop) x = hiss * (.19 + .73 * burst);
                else if (u >= 0)
                {
                    switch (name)
                    {
                        case "Knock": break;
                        case "Bell":
                        case "Urgent":
                            double ring=name=="Urgent" && u>=.14 ? u-.14 : u;
                            x+=.46*Math.Exp(-15*ring)*(Math.Sin((name=="Urgent"?1320:930)*Tau*ring)+.44*Math.Sin(1940*Tau*ring));
                            break;
                        case "FlipDue":
                            double p = u < .155 ? u : u - .155;
                            x += (.58 * Math.Sin(Tau * (660 - 2500 * p) * p) + .2 * white) * Math.Exp(-42 * p);
                            break;
                        case "Soft":
                        case "Firm":
                            double f = name == "Soft" ? 1210 : 740;
                            x += (.34 * Math.Sin(Tau * f * u) + .12 * Math.Sin(Tau * f * 2.65 * u))
                                * Math.Exp(-(name == "Soft" ? 15 : 3.2) * u);
                            break;
                        case "Crackle": x += white * (.19 + .72 * burst); break;
                        case "Burnt": x += .35 * Math.Tanh(4 * Math.Sin(Tau * 205 * u)) * (.6 + .4 * Math.Cos(17 * u)); break;
                        case "Flipped": x += hiss * .57 * Math.Sin(3.14 * u / .34); break;
                        case "Blocked": x += .7*Math.Sin(Tau*96*u)*Math.Exp(-17*u); break;
                        case "Released": x += Math.Sin(Tau * 460 * u) * .58 * Math.Exp(-25 * u); break;
                        default: throw new ArgumentException(name);
                    }
                }
                data[i] = (float)(x * Math.Min(1, (data.Length - i) / 450.0));
            }
            return data;
        }
    }
}
