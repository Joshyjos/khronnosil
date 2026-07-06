# ⏳ Khronnosil - Videojuego de Plataformas 2D

## 🚀 Descripción del Proyecto
Khronnosil es un videojuego de plataformas en 2D con una estética visual clásica de 16 bits (pixel art) enfocado en mecánicas interactivas de manipulación del tiempo. El proyecto está desarrollado de forma nativa en **Unity** utilizando **C#** como lenguaje de programación principal, y está optimizado estructuralmente para su correcto despliegue en plataformas móviles.

## 🛠️ Características Técnicas Desarrolladas
* **Físicas Personalizadas:** Control preciso de las mecánicas de movimiento y dinámicas de salto mediante la manipulación directa de vectores de velocidad (`linearVelocity`).
* **Sistema de Animación:** Implementación de máquinas de estados complejas mediante Animation Controllers para transiciones fluidas de los sprites.
* **Efectos Visuales de Inmersión:** Configuración de fondos dinámicos utilizando la técnica de scroll paralaje (Parallax Background).
* **Optimización Móvil:** Gestión eficiente de memoria y control del flujo de renderizado de hojas de sprites (Sprite Sheets) para asegurar una tasa de cuadros por segundo (FPS) estable.

## 📂 Estructura del Repositorio
* `/Assets`: Código fuente en C#, scripts de comportamiento, animaciones y recursos visuales estructurados.
* `/ProjectSettings`: Configuraciones globales de físicas, entradas y optimización para el motor gráfico.

---
*Nota: Proyecto de desarrollo activo enfocado en la aplicación práctica de patrones de diseño en videojuegos y optimización de software de entretenimiento.*

## 📈 Estado Actual del Proyecto y Próximos Pasos
El proyecto se encuentra actualmente en **fase activa de desarrollo (Work in Progress)**. Las mecánicas base de movimiento, control de físicas y renderizado ya están completamente operativas. 

Los siguientes hitos en el mapa de desarrollo son:
* Implementación del sistema de guardado local.
* Pulido y diseño de niveles adicionales (Level Design).
* Pruebas de optimización final en dispositivos móviles objetivos.