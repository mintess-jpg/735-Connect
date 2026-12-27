namespace ChanganApp
{
    // Quantize alpha coverage in small cells, preserving the source silhouette and model details.
    internal static class PixelSketch
    {
        internal static void Render(byte[] bgra,int width,int height,byte red,byte green,byte blue)
        {
            int step=System.Math.Max(1,(width+108)/216);
            for(int y=0;y<height;y+=step)
            for(int x=0;x<width;x+=step)
            {
                int right=System.Math.Min(width,x+step),bottom=System.Math.Min(height,y+step);
                int sum=0,peak=0;
                for(int j=y;j<bottom;j++)
                for(int i=x;i<right;i++){int a=bgra[4*(j*width+i)+3];sum+=a;if(a>peak)peak=a;}
                int coverage=sum/((right-x)*(bottom-y));
                // Retain narrow highlights without an interpolated fringe.
                int tone=(3*coverage+peak)/4;
                byte alpha=(byte)(tone<32?0:tone<65?74:tone<105?136:tone<165?202:255);
                for(int j=y;j<bottom;j++)
                for(int i=x;i<right;i++)
                {
                    int k=4*(j*width+i);
                    bgra[k]=blue;bgra[k+1]=green;bgra[k+2]=red;bgra[k+3]=alpha;
                }
            }
        }
    }
}
