using System;

public struct Vector2D
{
    #region ================== Constants

    private const float TINY_VALUE = 0.0000000001f;

    #endregion

    #region ================== Variables

    // Coordenadas
    public float x;
    public float y;

    #endregion

    #region ================== Constructors

    // Constructor
    public Vector2D(float x, float y)
    {
        this.x = x;
        this.y = y;
    }

    // Constructor
    /*public Vector2D(Vector3D v)
    {
        this.x = v.x;
        this.y = v.y;
    }*/

    #endregion

    #region ================== Statics

    // Conversion to Vector3D
    /*public static implicit operator Vector3D(Vector2D a)
    {
        return new Vector3D(a);
    }*/

    // Suma dos vectores
    public static Vector2D operator +(Vector2D a, Vector2D b)
    {
        return new Vector2D(a.x + b.x, a.y + b.y);
    }

    // Suma a un vector
    public static Vector2D operator +(float a, Vector2D b)
    {
        return new Vector2D(a + b.x, a + b.y);
    }

    // Suma a un vector
    public static Vector2D operator +(Vector2D a, float b)
    {
        return new Vector2D(a.x + b, a.y + b);
    }

    // Resta dos vectores
    public static Vector2D operator -(Vector2D a, Vector2D b)
    {
        return new Vector2D(a.x - b.x, a.y - b.y);
    }

    // Resta de un vector
    public static Vector2D operator -(Vector2D a, float b)
    {
        return new Vector2D(a.x - b, a.y - b);
    }

    // Resta de un vector
    public static Vector2D operator -(float a, Vector2D b)
    {
        return new Vector2D(a - b.x, a - b.y);
    }

    // Invierte un vector
    public static Vector2D operator -(Vector2D a)
    {
        return new Vector2D(-a.x, -a.y);
    }

    // Escala un vector
    public static Vector2D operator *(float s, Vector2D a)
    {
        return new Vector2D(a.x * s, a.y * s);
    }

    // Escala un vector
    public static Vector2D operator *(Vector2D a, float s)
    {
        return new Vector2D(a.x * s, a.y * s);
    }

    // Escala un vector
    public static Vector2D operator *(Vector2D a, Vector2D b)
    {
        return new Vector2D(a.x * b.x, a.y * b.y);
    }

    // Escala un vector
    public static Vector2D operator /(float s, Vector2D a)
    {
        return new Vector2D(a.x / s, a.y / s);
    }

    // Escala un vector
    public static Vector2D operator /(Vector2D a, float s)
    {
        return new Vector2D(a.x / s, a.y / s);
    }

    // Escala un vector
    public static Vector2D operator /(Vector2D a, Vector2D b)
    {
        return new Vector2D(a.x / b.x, a.y / b.y);
    }

    // Calcula el producto escalar
    public static float DotProduct(Vector2D a, Vector2D b)
    {
        // Calcular y retornar el producto escalar
        return a.x * b.x + a.y * b.y;
    }

    // Calcula el producto vectorial
    public static Vector2D CrossProduct(Vector2D a, Vector2D b)
    {
        Vector2D result = new Vector2D();

        // Calcular y retornar el producto vectorial
        result.x = a.y * b.x;
        result.y = a.x * b.y;
        return result;
    }

    // Compara un vector
    public static bool operator ==(Vector2D a, Vector2D b)
    {
        return (a.x == b.x) && (a.y == b.y);
    }

    // Compara un vector
    public static bool operator !=(Vector2D a, Vector2D b)
    {
        return (a.x != b.x) || (a.y != b.y);
    }

    // Refleja el vector v sobre el espejo m
    // ¡Nota que el espejo m debe estar normalizado!
    // R = V - 2 * M * (M dot V)
    public static Vector2D Reflect(Vector2D v, Vector2D m)
    {
        // Obtener el producto escalar de v y m
        float dp = Vector2D.DotProduct(m, v);

        // Crear el vector reflejado
        Vector2D mv = new Vector2D();
        mv.x = v.x - (2f * m.x * dp);
        mv.y = v.y - (2f * m.y * dp);

        // Retornar el vector reflejado
        return mv;
    }

    // Retorna el vector invertido
    public static Vector2D Reversed(Vector2D v)
    {
        // Retornar vector invertido
        return new Vector2D(-v.x, -v.y);
    }

    // Retorna un vector desde un ángulo
    public static Vector2D FromAngle(float angle)
    {
        // Retornar vector desde ángulo
        return new Vector2D((float)Math.Sin(angle), -(float)Math.Cos(angle));
    }

    // Retorna un vector desde un ángulo con una longitud dada
    public static Vector2D FromAngle(float angle, float length)
    {
        // Retornar vector desde ángulo
        return FromAngle(angle) * length;
    }

    // Calcula el ángulo
    public static float GetAngle(Vector2D a, Vector2D b)
    {
        // Calcular y retornar el ángulo
        return -(float)Math.Atan2(-(a.y - b.y), (a.x - b.x)) + Angle2D.PIHALF;//mxd //(float)Math.PI * 0.5f;
    }

    // Retorna la distancia al cuadrado entre dos puntos
    public static float DistanceSq(Vector2D a, Vector2D b)
    {
        Vector2D d = a - b;
        return d.GetLengthSq();
    }

    // Retorna la distancia entre dos puntos
    public static float Distance(Vector2D a, Vector2D b)
    {
        Vector2D d = a - b;
        return d.GetLength();
    }

    // Retorna la distancia Manhattan entre dos puntos
    public static float ManhattanDistance(Vector2D a, Vector2D b)
    {
        Vector2D d = a - b;
        return Math.Abs(d.x) + Math.Abs(d.y);
    }

    #endregion

    #region ================== Methods

    // Retorna el vector perpendicular simplemente creando una normal
    public Vector2D GetPerpendicular()
    {
        return new Vector2D(-y, x);
    }

    // Retorna un vector con el signo de todos los componentes
    public Vector2D GetSign()
    {
        return new Vector2D(Math.Sign(x), Math.Sign(y));
    }

    // Calcula el ángulo
    public float GetAngle()
    {
        //mxd. Nos aseguramos de que el ángulo esté en el rango [0 .. PI2]...
        float angle = -(float)Math.Atan2(-y, x) + Angle2D.PIHALF;
        if (angle < 0f) angle += Angle2D.PI2;
        return angle;
    }

    // Calcula la longitud
    public float GetLength()
    {
        // Calcular y retornar la longitud
        return (float)Math.Sqrt(x * x + y * y);
    }

    // Calcula la longitud al cuadrado
    public float GetLengthSq()
    {
        // Calcular y retornar la longitud al cuadrado
        return x * x + y * y;
    }

    // Calcula la longitud
    public float GetManhattanLength()
    {
        // Calcular y retornar la longitud
        return Math.Abs(x) + Math.Abs(y);
    }

    // Retorna un vector normalizado
    public Vector2D GetNormal()
    {
        float lensq = this.GetLengthSq();
        if (lensq > TINY_VALUE)
        {
            // Dividir cada elemento por la longitud
            float mul = 1f / (float)Math.Sqrt(lensq);
            return new Vector2D(x * mul, y * mul);
        }
        else
        {
            // No se puede crear la normal
            return new Vector2D(0f, 0f);
        }
    }

    // Escala el vector
    public Vector2D GetScaled(float s)
    {
        // Escalar el vector
        return new Vector2D(x * s, y * s);
    }

    // Cambia la longitud del vector
    public Vector2D GetFixedLength(float l)
    {
        // Normalizar, luego escalar
        return this.GetNormal().GetScaled(l);
    }

    // Salida
    public override string ToString()
    {
        return x + ", " + y;
    }

    // Transformar
    public Vector2D GetTransformed(float offsetx, float offsety, float scalex, float scaley)
    {
        return new Vector2D((x + offsetx) * scalex, (y + offsety) * scaley);
    }

    // Transformación inversa
    public Vector2D GetInvTransformed(float invoffsetx, float invoffsety, float invscalex, float invscaley)
    {
        return new Vector2D((x * invscalex) + invoffsetx, (y * invscaley) + invoffsety);
    }

    // Rotar (Añadido por Anders Åstrand 2008-05-18)
    public Vector2D GetRotated(float theta)
    {
        float cos = (float)Math.Cos(theta);
        float sin = (float)Math.Sin(theta);
        float rx = cos * x - sin * y;
        float ry = sin * x + cos * y;
        return new Vector2D(rx, ry);
    }

    // Verifica si el Vector tiene valores válidos para x e y
    public bool IsFinite()
    {
        return !float.IsNaN(x) && !float.IsNaN(y) && !float.IsInfinity(x) && !float.IsInfinity(y);
    }

    //mxd. Añadido para hacer al compilador un poco más feliz...
    public override int GetHashCode()
    {
        return base.GetHashCode();
    }

    //mxd. Añadido para hacer al compilador un poco más feliz...
    public override bool Equals(object obj)
    {
        if (!(obj is Vector2D)) return false;

        Vector2D other = (Vector2D)obj;

        if (x != other.x) return false;
        if (y != other.y) return false;
        return true;
    }

    #endregion
}