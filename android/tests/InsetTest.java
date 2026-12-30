package az.mintess.connect735;
public final class InsetTest {
 static void check(String dump,int expected){
  if(Safezone.detect(dump)!=expected)throw new AssertionError(dump);
 }
 public static void main(String[] args){
  check("Display: mDisplayId=0\n mStable=[0,149][1920,946]\nDisplay: mDisplayId=1\n mStable=[0,51][1280,700]",149);
  check("mStable=Rect(0, 68 - 1440, 1900)",68);
  check("mStable=[0,0][1920,586]",0);
  check("mStable=[0,998][1920,1080]",0);
  check("mStable=[0,60][1920,1080]\nmStable=[0,20][1920,960]",0);
  check("InsetsSource: {3 mType=statusBars mFrame=[0,0][1920,61] mVisible=true}",61);
  check("InsetsSource: {mType=ITYPE_STATUS_BAR mFrame=[0,0][1920,84] mVisible=false}",0);
  check("navigationBars mFrame=[0,950][1920,1080]",0);
  check("mStableFullscreen=[0,128][1920,946]",0);
 }
}
