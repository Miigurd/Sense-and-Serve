// Unity, Editor or Play Mode. Matched eight-standard-guest workloads, no physical timing.
using UnityEngine;
using System.Linq;
using System.Collections.Generic;
var report=new System.Text.StringBuilder();
for(int level=1;level<=3;level++)
{
    var menu=RecipeDatabase.Instance.GetRecipesForLevel(level);
    int n=menu.Count;
    foreach(int day in new[]{1,2,3})
    {
        int hits=0,waste=0,sales=0,distinct=0,peak=0;
        var random=new System.Random(4815+level);
        const int shifts=3000;
        for(int i=0;i<shifts;i++)
        {
            var featured=menu[i%n];
            var ordered=menu.Skip(i%n).Concat(menu.Take(i%n)).ToList();
            var plan=RestaurantEvent.Draw(level,day,RestaurantEventKind.Normal,random,ordered,RestaurantEventKind.FeaturedDish);
            var draw=new FeaturedDemand(plan,ordered);
            int count=0,run=0;
            var seen=new HashSet<string>();
            for(int j=0;j<8;j++)
            {
                float roll=(float)random.NextDouble();
                var ordinary=ordered[System.Math.Min(n-1,(int)(roll*n))].recipeName;
                string name=draw.Next(ordinary,roll);
                if(name==featured.recipeName){count++;run++;}else run=0;
                peak=System.Math.Max(peak,run);
                seen.Add(name);
                sales+=menu.Single(r=>r.recipeName==name).price;
            }
            hits+=count;
            distinct+=seen.Count;
            waste+=System.Math.Max(0,3-count);
        }
        double share=(double)hits/(shifts*8);
        double target=day==1?1d/n:day==2?.44:.52;
        if(System.Math.Abs(share-target)>.025 || (day>1 && peak>2) || distinct<shifts*2)
            throw new System.Exception($"Demand outside range L{level} D{day}: {share}");
        report.AppendLine(System.FormattableString.Invariant($"L{level} D{day} share={share:P2} variety={distinct/(double)shifts:F2} unsold={waste/(double)shifts:F2} base={sales/(double)shifts:F2} streak={peak}"));
    }
}
Debug.Log("[DishStudy] "+report);
return report.ToString();
