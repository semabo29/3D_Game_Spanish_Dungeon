# Escultor

Genera los modelos del juego con formas suaves (campos de distancia), los simplifica, hornea la sombra de los
rincones y los guarda en `SpanishDungeon/Assets/Resources/Modelos/<nombre>.bytes`. El juego los carga con
`Escultura.cs` y sustituyen al modelo de cubos que tuviera el mismo nombre.

    ./esculpir.sh Archivo [filtros] [--detalle]     # compila solo Modelos/Archivo.cs y esculpe lo que empiece por el filtro

Cada modelo deja una foto en `vistas/<nombre>.png`: vista de juego, frente, lado y espalda; si está articulado, además
pose de andar y primer plano de la cabeza. `filtro!` exige el nombre exacto. `--detalle` dice los triángulos de cada capa.

## Cómo se escribe un modelo

    using static Forma;
    static class MisModelos
    {
        [Escultura] static Modelo Botijo() { var m = new Modelo("botijo"); m.Pieza("Todo").Mas(forma, Mat.Piedra("#D9A066")); return m; }
        [Escultura] static IEnumerable<Modelo> Palmeras() { for (int v = 0; v < 3; v++) yield return Palmera(v); }
    }

- Unidades: 1 = una casilla. x derecha, y arriba, z delante. En pantalla 1 unidad son unos 100 px y se ve desde arriba (35 grados).
- `Forma` (ver Forma.cs): Bola, Elipse, Capsula, Caja (medidas completas), Cilindro, Aro, Torno (perfil girado), Silueta (dibujo
  2D con grosor), Tubo (curva suave con radios), Texto, Union, Fundir(k, ...) (une como arcilla), .Menos, .Corte, .Recortar(punto, normal)
  (deja lo que está DETRÁS de la normal), .Mover, .Girar, .GirarEn, .Escalar, .Doble (simetría en x), .Reflejo, .Inflar, .Cascara,
  .Ruido (relieve irregular), .Relieve (relieve a medida).
- `Mat`: Piel, Tela, Cuero, Pelo, Plastico, Mate, Metalico, Piedra, Madera, Brilla (emite luz), Ventana (de noche el juego enciende
  algunas: UNA CAPA POR VENTANA o grupito, para que se enciendan por separado). `pinta` permite cambiar el color según el punto.
- Un cambio de material = otra capa (`Mas`). Las capas se atraviesan sin problema: lo tapado se elimina solo.
- `res`: tamaño de la rejilla. Tiene que ser menor que la mitad del detalle más fino de esa capa. Muy pequeño en algo grande es lento.
- `Modelo.Tolerancia` y `tol` por capa: cuánto se simplifica. Es lo que manda en el número de triángulos.
- Los nombres terminados en número son variantes; el juego elige una (con 3 variantes basta).

## Estilo

Realismo amable, como una figura de colección bien pintada: proporciones creíbles, volúmenes redondeados, materiales reconocibles
(barro, hierro, tela, pelo), cantos biselados, algo de irregularidad y desgaste. NADA de cubos ni escalones. Colores ricos pero no
chillones, con variación (usa `pinta` con Azar.Ruido para que no sean planos). La silueta tiene que leerse a 60-150 px.
Todo original y castizo: no copiar personajes, marcas ni diseños de otros juegos o películas, ni parecerse a personas reales.

## Presupuesto de triángulos

Personaje 12-18 mil; jefe 15-25 mil; objeto pequeño 600-2500; losa < 350 (hay 200 por sala); muro < 700; edificio o árbol de fondo
1500-4000 (se ven pequeños: Tolerancia 0.006-0.012); nube, ola y pájaro 100-500.
