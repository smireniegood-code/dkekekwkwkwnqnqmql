// Normalized timing shared by the three Drink actions in create_animations.py.
public readonly struct DrinkPose {
    public readonly float grip, tilt, remaining;
    public readonly bool consumed;

    static float Ramp(float t,float start,float end){
        float u=System.Math.Max(0,System.Math.Min(1,(t-start)/(end-start)));
        return u*u*(3-2*u);
    }

    public DrinkPose(float seconds,bool candy){
        float t=seconds/Match.DrinkSeconds;
        grip=Ramp(t,.10f,.30f)*(1-Ramp(t,.83f,.99f));
        tilt=65*Ramp(t,.48f,.64f)*(1-Ramp(t,.74f,.87f));
        remaining=1-Ramp(t,.54f,.74f);
        consumed=candy&&t>=.7f;
    }
}
