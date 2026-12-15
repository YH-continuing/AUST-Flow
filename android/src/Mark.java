package cn.austflow.mobile;

import android.content.Context;
import android.graphics.*;
import android.view.View;

final class Mark extends View {
    private final int kind,color;
    Mark(Context c,int kind,int color){
        super(c);this.kind=kind;this.color=color;
        setImportantForAccessibility(IMPORTANT_FOR_ACCESSIBILITY_NO);
    }
    protected void onDraw(Canvas c){
        float k=Math.min(getWidth(),getHeight())/24f;
        c.translate((getWidth()-24*k)/2,(getHeight()-24*k)/2);
        c.scale(k,k);
        Paint p=new Paint(Paint.ANTI_ALIAS_FLAG);
        p.setStrokeJoin(Paint.Join.ROUND);p.setStrokeCap(Paint.Cap.ROUND);
        p.setStyle(Paint.Style.STROKE);p.setStrokeWidth(1.85f);p.setColor(color);
        switch(kind){
            case 0:
                for(int r=6;r<=16;r+=5)c.drawArc(12-r,20-r,12+r,20+r,231,78,false,p);
                p.setStyle(Paint.Style.FILL);c.drawCircle(12,19,1.45f,p);break;
            case 1:
                c.drawCircle(12,8,3.7f,p);c.drawArc(4.5f,14,19.5f,26,180,180,false,p);break;
            case 2:
                c.drawArc(4,4,20,20,206,130,false,p);c.drawArc(4,4,20,20,26,130,false,p);
                c.drawLines(new float[]{19.5f,4,19.5f,9,19.5f,9,14.5f,9,4.5f,20,4.5f,15,4.5f,15,9.5f,15},p);break;
            case 3:
                c.drawCircle(12,12,9,p);c.drawOval(8,3,16,21,p);c.drawLine(3,12,21,12,p);break;
            case 4:
                c.drawRoundRect(5,3,19,21,3,3,p);for(int y=8;y<=16;y+=4)c.drawLine(9,y,15,y,p);break;
            case 5:
                c.drawRoundRect(2,6,20,18,3,3,p);c.drawLine(22.5f,10,22.5f,14,p);
                c.drawLine(6,10,6,14,p);c.drawLine(10,10,10,14,p);break;
            case 6:
                c.drawLines(new float[]{9,6,15,12,15,12,9,18},p);break;
        }
    }
}
