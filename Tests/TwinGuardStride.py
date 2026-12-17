"""Flat-floor, constant-speed contact check: python Tests/TwinGuardStride.py.
Reads the actual installed bind transforms. Replays the contact geometry of
GuardBody.cs for two gaits, both feet and 72 direction headings. This is the
steady-motion reference; smoothing at a start, stop or sharp turn is excluded.
"""
from pathlib import Path
from math import pi,cos,sin,sqrt,hypot,dist
from struct import unpack_from

root=Path(__file__).resolve().parents[1]
body=(root/'Assets/Scripts/GuardBody.cs').read_text(encoding='utf8')
remote=(root/'Assets/Scripts/RemoteGuardAvatar.cs').read_text(encoding='utf8')
assert 'float gait = GuardBody.StepSpan(running);' in remote
for anchor in ('running ? 1.03f : .76f','running ? .748f : .65f','Mathf.Sqrt(skin.bind[8].y/.945f)',
               'support=reach/(2f*StepSpan(running))','phase/(Mathf.PI*2f)-.25f+.5f*support',
               'running ? .093f : .057f','swing*swing+.034f','t*(1f-t)*(1f-2f*t)'):
    assert anchor in body,('Update the gait reference for source change:',anchor)

def audit(model,running):
    data=(root/'Assets/Resources'/('TwinGuard'+model+'.bytes')).read_bytes()
    rig=[unpack_from('<3f',data,16+24*i) for i in range(17)]
    span=1.03 if running else .76
    reach=(.748 if running else .65)*sqrt(rig[8][1]/.945)
    support=reach/(2*span)
    samples=0
    slip=vertical=0
    assert 0<support<.5
    for theta in (2*pi*i/72 for i in range(72)):
        dx,dz=sin(theta),cos(theta)
        for j in (8,14):
            hx,hy,hz=rig[0]
            x,y,z=[rig[j][i]-rig[0][i] for i in range(3)]
            extension=dist(rig[j],rig[j+1])+dist(rig[j+1],rig[j+2])-.0001
            ax,ay,az=rig[j+2]
            planted=(ax+dx*reach*.5,az+dz*reach*.5)
            for sample in range(121):
                t=sample/120
                phase=2*pi*(.25+(t-.5)*support)+ (0 if j==8 else pi)
                swing,sway=cos(phase),sin(phase)
                roll=-sway*2*pi/180
                yaw=swing*(10 if running else 6)*pi/180
                bob=(.093 if running else .057)*swing*swing+.034
                u=x*cos(roll)-y*sin(roll)
                px=hx-sway*.026 + u*cos(yaw)+z*sin(yaw)
                py=hy-bob + x*sin(roll)+y*cos(roll)
                pz=hz - u*sin(yaw)+z*cos(yaw)
                tx=ax+dx*(.5-t)*reach
                tz=az+dz*(.5-t)*reach
                normalized=min(1.,extension/hypot(tx-px,ay-py,tz-pz))
                worldX=px+(tx-px)*normalized+dx*(2*span*support*t)
                worldZ=pz+(tz-pz)*normalized+dz*(2*span*support*t)
                vertical=max(vertical,abs((py-ay)*(1-normalized)))
                slip=max(slip,dist((worldX,worldZ),planted))
                samples+=1
    assert slip<.001 and vertical<.001,(slip,vertical)
    # Velocity is continuous through toe-off and touchdown.
    air=lambda t: 3*t*t-2*t*t*t-.5-(1-support)/support*t*(1-t)*(1-2*t)
    h=.000001
    for t in (0.,1.):
        residual=(air(t+h)-air(t-h))/(2*h*(1-support))+1/support
        assert abs(residual)<.00001,residual
    print('PASS',model,'sprint' if running else 'walk',samples,'samples;',
          'maximum horizontal error',round(slip*1000,4),'mm; vertical error',round(vertical*1000,4),'mm')

if __name__=='__main__':
    for model in ('Male','Female'):
        audit(model,False)
        audit(model,True)

