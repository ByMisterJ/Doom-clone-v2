using System;

public struct Line2D
{
    #region ================== Constants

    #endregion

    #region ================== Variables

    // Coordenadas
    public Vector2D v1;
    public Vector2D v2;

    #endregion

    #region ================== Constructors

    // Constructor
    public Line2D(Vector2D v1, Vector2D v2)
    {
        this.v1 = v1;
        this.v2 = v2;
    }

    // Constructor
    public Line2D(Vector2D v1, float x2, float y2)
    {
        this.v1 = v1;
        this.v2 = new Vector2D(x2, y2);
    }

    // Constructor
    public Line2D(float x1, float y1, Vector2D v2)
    {
        this.v1 = new Vector2D(x1, y1);
        this.v2 = v2;
    }

    // Constructor
    public Line2D(float x1, float y1, float x2, float y2)
    {
        this.v1 = new Vector2D(x1, y1);
        this.v2 = new Vector2D(x2, y2);
    }

    //mxd. Constructor
    public Line2D(Linedef line)
    {
        this.v1 = line.Start.Position;
        this.v2 = line.End.Position;
    }

    #endregion

    #region ================== Statics

    // Calcula la longitud
    public static float GetLength(float dx, float dy)
    {
        // Calcular y retornar la longitud
        return (float)Math.Sqrt(GetLengthSq(dx, dy));
    }

    // Calcula el cuadrado de la longitud
    public static float GetLengthSq(float dx, float dy)
    {
        // Calcular y retornar la longitud
        return dx * dx + dy * dy;
    }

    // Calcula la normal de una línea
    public static Vector2D GetNormal(float dx, float dy)
    {
        return new Vector2D(dx, dy).GetNormal();
    }

    //mxd. Verifica si las líneas dadas se intersectan
    public static bool GetIntersection(Line2D line1, Line2D line2)
    {
        return GetIntersection(line1.v1, line1.v2, line2.v1.x, line2.v1.y, line2.v2.x, line2.v2.y);
    }

    // Verifica si la línea intersecta con las coordenadas de línea dadas
    public static bool GetIntersection(Vector2D v1, Vector2D v2, float x3, float y3, float x4, float y4)
    {
        float u_ray, u_line;
        return GetIntersection(v1, v2, x3, y3, x4, y4, out u_ray, out u_line);
    }

    // Verifica si la línea intersecta con las coordenadas de línea dadas
    public static bool GetIntersection(Vector2D v1, Vector2D v2, float x3, float y3, float x4, float y4, out float u_ray)
    {
        float u_line;
        return GetIntersection(v1, v2, x3, y3, x4, y4, out u_ray, out u_line, true);
    }

    //mxd. Verifica si la línea intersecta con las coordenadas de línea dadas
    public static bool GetIntersection(Vector2D v1, Vector2D v2, float x3, float y3, float x4, float y4, out float u_ray, bool bounded)
    {
        float u_line;
        return GetIntersection(v1, v2, x3, y3, x4, y4, out u_ray, out u_line, bounded);
    }

    //mxd. Obtiene el punto de intersección entre las líneas dadas
    public static Vector2D GetIntersectionPoint(Line2D line1, Line2D line2, bool bounded)
    {
        float u_ray, u_line;
        if (GetIntersection(line1.v1, line1.v2, line2.v1.x, line2.v1.y, line2.v2.x, line2.v2.y, out u_ray, out u_line, bounded))
            return GetCoordinatesAt(line2.v1, line2.v2, u_ray);

        // Sin éxito...
        return new Vector2D(float.NaN, float.NaN);
    }

    // Verifica si la línea intersecta con las coordenadas de línea dadas
    public static bool GetIntersection(Vector2D v1, Vector2D v2, float x3, float y3, float x4, float y4, out float u_ray, out float u_line)
    {
        return GetIntersection(v1, v2, x3, y3, x4, y4, out u_ray, out u_line, true);
    }

    // Verifica si la línea intersecta con las coordenadas de línea dadas
    public static bool GetIntersection(Vector2D v1, Vector2D v2, float x3, float y3, float x4, float y4, out float u_ray, out float u_line, bool bounded)
    {
        // Calcular divisor
        float div = (y4 - y3) * (v2.x - v1.x) - (x4 - x3) * (v2.y - v1.y);

        // ¿Se puede probar?
        if (div != 0.0f)
        {
            // Calcular la distancia de intersección desde la línea
            u_line = ((x4 - x3) * (v1.y - y3) - (y4 - y3) * (v1.x - x3)) / div;

            // Calcular la distancia de intersección desde el rayo
            u_ray = ((v2.x - v1.x) * (v1.y - y3) - (v2.y - v1.y) * (v1.x - x3)) / div;

            // Retornar si hay intersección
            if (bounded && (u_ray < 0.0f || u_ray > 1.0f || u_line < 0.0f || u_line > 1.0f)) return false; //mxd
            return true;
        }

        // No se puede detectar la intersección
        u_line = float.NaN;
        u_ray = float.NaN;
        return false;
    }

    // Verifica en qué lado de la línea están las coordenadas dadas
    // retorna < 0 para el lado frontal (derecho), > 0 para el lado trasero (izquierdo) y 0 si está en la línea
    public static float GetSideOfLine(Vector2D v1, Vector2D v2, Vector2D p)
    {
        // Calcular y retornar información del lado
        return (p.y - v1.y) * (v2.x - v1.x) - (p.x - v1.x) * (v2.y - v1.y);
    }

    // Retorna la distancia más corta desde las coordenadas dadas hasta la línea
    public static float GetDistanceToLine(Vector2D v1, Vector2D v2, Vector2D p, bool bounded)
    {
        return (float)Math.Sqrt(GetDistanceToLineSq(v1, v2, p, bounded));
    }

    // Retorna la distancia más corta desde las coordenadas dadas hasta la línea
    public static float GetDistanceToLineSq(Vector2D v1, Vector2D v2, Vector2D p, bool bounded)
    {
        // Calcular desplazamiento de intersección
        float u = ((p.x - v1.x) * (v2.x - v1.x) + (p.y - v1.y) * (v2.y - v1.y)) / GetLengthSq(v2.x - v1.x, v2.y - v1.y);

        if (bounded)
        {
            /*
            // Limit intersection offset to the line
            float lbound = 1f / GetLength(v2.x - v1.x, v2.y - v1.y);
            float ubound = 1f - lbound;
            if(u < lbound) u = lbound;
            if(u > ubound) u = ubound;
            */
            if (u < 0f) u = 0f; else if (u > 1f) u = 1f;
        }

        // Calcular punto de intersección
        Vector2D i = v1 + u * (v2 - v1);

        // Retornar distancia entre la intersección y el punto
        // que es la distancia más corta a la línea
        float ldx = p.x - i.x;
        float ldy = p.y - i.y;
        return ldx * ldx + ldy * ldy;
    }

    // Retorna las coordenadas de desplazamiento en la línea más cercanas a las coordenadas dadas
    public static float GetNearestOnLine(Vector2D v1, Vector2D v2, Vector2D p)
    {
        // Calcular y retornar el desplazamiento de intersección
        return ((p.x - v1.x) * (v2.x - v1.x) + (p.y - v1.y) * (v2.y - v1.y)) / GetLengthSq(v2.x - v1.x, v2.y - v1.y);
    }

    // Retorna las coordenadas en una posición específica de la línea
    public static Vector2D GetCoordinatesAt(Vector2D v1, Vector2D v2, float u)
    {
        // Calcular y retornar el desplazamiento de intersección
        return new Vector2D(v1.x + u * (v2.x - v1.x), v1.y + u * (v2.y - v1.y));
    }

    #endregion

    #region ================== Methods

    // Retorna el vector perpendicular simplemente creando una normal
    public Vector2D GetPerpendicular()
    {
        Vector2D d = GetDelta();
        return new Vector2D(-d.y, d.x);
    }

    // Calcula el ángulo
    public float GetAngle()
    {
        // Calcular y retornar el ángulo
        Vector2D d = GetDelta();
        return -(float)Math.Atan2(-d.y, d.x) + Angle2D.PIHALF;
    }

    public Vector2D GetDelta() { return v2 - v1; }

    public float GetLength() { return Line2D.GetLength(v2.x - v1.x, v2.y - v1.y); }
    public float GetLengthSq() { return Line2D.GetLengthSq(v2.x - v1.x, v2.y - v1.y); }

    // Salida
    public override string ToString()
    {
        return "(" + v1 + ") - (" + v2 + ")";
    }

    public bool GetIntersection(float x3, float y3, float x4, float y4)
    {
        return Line2D.GetIntersection(v1, v2, x3, y3, x4, y4);
    }

    public bool GetIntersection(float x3, float y3, float x4, float y4, out float u_ray)
    {
        return Line2D.GetIntersection(v1, v2, x3, y3, x4, y4, out u_ray, true);
    }

    public bool GetIntersection(float x3, float y3, float x4, float y4, out float u_ray, bool bounded)
    {
        return Line2D.GetIntersection(v1, v2, x3, y3, x4, y4, out u_ray, bounded);
    }

    public bool GetIntersection(float x3, float y3, float x4, float y4, out float u_ray, out float u_line)
    {
        return Line2D.GetIntersection(v1, v2, x3, y3, x4, y4, out u_ray, out u_line);
    }

    public bool GetIntersection(Line2D ray)
    {
        return Line2D.GetIntersection(v1, v2, ray.v1.x, ray.v1.y, ray.v2.x, ray.v2.y);
    }

    public bool GetIntersection(Line2D ray, out float u_ray)
    {
        return Line2D.GetIntersection(v1, v2, ray.v1.x, ray.v1.y, ray.v2.x, ray.v2.y, out u_ray, true);
    }

    public bool GetIntersection(Line2D ray, out float u_ray, bool bounded)
    {
        return Line2D.GetIntersection(v1, v2, ray.v1.x, ray.v1.y, ray.v2.x, ray.v2.y, out u_ray, bounded);
    }

    public bool GetIntersection(Line2D ray, out float u_ray, out float u_line)
    {
        return Line2D.GetIntersection(v1, v2, ray.v1.x, ray.v1.y, ray.v2.x, ray.v2.y, out u_ray, out u_line);
    }

    public float GetSideOfLine(Vector2D p)
    {
        return Line2D.GetSideOfLine(v1, v2, p);
    }

    public float GetDistanceToLine(Vector2D p, bool bounded)
    {
        return Line2D.GetDistanceToLine(v1, v2, p, bounded);
    }

    public float GetDistanceToLineSq(Vector2D p, bool bounded)
    {
        return Line2D.GetDistanceToLineSq(v1, v2, p, bounded);
    }

    public float GetNearestOnLine(Vector2D p)
    {
        return Line2D.GetNearestOnLine(v1, v2, p);
    }

    public Vector2D GetCoordinatesAt(float u)
    {
        return Line2D.GetCoordinatesAt(v1, v2, u);
    }

    #endregion
}