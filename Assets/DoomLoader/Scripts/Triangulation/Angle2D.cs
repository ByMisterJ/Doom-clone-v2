using System;

public struct Angle2D
{
    #region ================== Constants

    public const float PI = (float)Math.PI;
    public const float PIHALF = (float)Math.PI * 0.5f;
    public const float PI2 = (float)Math.PI * 2f;
    public const float PIDEG = 57.295779513082320876798154814105f;
    public const float SQRT2 = 1.4142135623730950488016887242097f;

    #endregion

    #region ================== Methods

    // Convierte el ángulo de Doom a un ángulo real
    public static float DoomToReal(int doomangle)
    {
        return (float)Math.Round(Normalized(DegToRad((doomangle + 90))), 4);
    }

    // Convierte el ángulo real al ángulo de Doom
    public static int RealToDoom(float realangle)
    {
        return (int)Math.Round(RadToDeg(Normalized(realangle - PIHALF)));
    }

    // Convierte grados a radianes
    public static float DegToRad(float deg)
    {
        return deg / PIDEG;
    }

    // Convierte radianes a grados
    public static float RadToDeg(float rad)
    {
        return rad * PIDEG;
    }

    // Normaliza un ángulo
    public static float Normalized(float a)
    {
        while (a < 0f) a += PI2;
        while (a >= PI2) a -= PI2;
        return a;
    }

    // Devuelve la diferencia entre dos ángulos
    public static float Difference(float a, float b)
    {
        // Calcular el ángulo delta
        float d = Normalized(a) - Normalized(b);

        // Hacer correcciones para la barrera cero
        if (d < 0f) d += PI2;
        if (d > PI) d = PI2 - d;

        // Retornar resultado
        return d;
    }

    //mxd. Adaptación de Slade 3 MathStuff::angle2DRad...
    //Devuelve el ángulo entre los puntos 2D [p1], [p2] y [p3]
    public static float GetAngle(Vector2D p1, Vector2D p2, Vector2D p3)
    {
        // From: http://stackoverflow.com/questions/3486172/angle-between-3-points
        // modificado para no convertir a grados
        Vector2D ab = new Vector2D(p2.x - p1.x, p2.y - p1.y);
        Vector2D cb = new Vector2D(p2.x - p3.x, p2.y - p3.y);

        // producto escalar
        float dot = (ab.x * cb.x + ab.y * cb.y);

        // cuadrado de la longitud de ambos vectores
        float abSqr = ab.x * ab.x + ab.y * ab.y;
        float cbSqr = cb.x * cb.x + cb.y * cb.y;

        // cuadrado del coseno del ángulo necesario
        float cosSqr = dot * dot / abSqr / cbSqr;

        // esta es una igualdad trigonométrica conocida:
        // cos(alpha * 2) = [ cos(alpha) ]^2 * 2 - 1
        float cos2 = 2.0f * cosSqr - 1.0f;

        // Aquí está la única invocación de la función pesada.
        // Es buena idea verificar explícitamente si cos2 está dentro del rango [-1 .. 1]
        float alpha2 =
            (cos2 <= -1) ? PI :
            (cos2 >= 1) ? 0.0f :
            (float)Math.Acos(cos2);

        float rs = alpha2 * 0.5f;

        // Ahora resolver las ambigüedades.
        // 1. Si el producto escalar de dos vectores es negativo - el ángulo es definitivamente
        // mayor de 90 grados. Aún así no tenemos información sobre el signo del ángulo.

        // NOTA: Esta ambigüedad es consecuencia de nuestro método: calcular el coseno
        // del ángulo doble. Esto nos permite eliminar la llamada a sqrt.
        if (dot < 0) rs = PI - rs;

        // 2. Determinar el signo. Para esto usaremos el Determinante de dos vectores.
        float det = (ab.x * cb.y - ab.y * cb.x);
        if (det < 0) rs = (2.0f * PI) - rs;

        return rs;
    }

    #endregion
}