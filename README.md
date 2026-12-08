# Sistema interactivo para estimulación motriz básica en adultos mayores

Sistema de escritorio en 2D que propone ejercicios de movimiento de brazos a adultos mayores mediante minijuegos controlados con una cámara web. El sistema detecta la postura del usuario con MediaPipe Pose y no requiere mando ni contacto físico con el equipo.

> Este software es un prototipo académico. No es un dispositivo médico ni sustituye la valoración de un profesional de la salud.

## Funcionalidades

- **Tres minijuegos** con tres niveles de dificultad (Fácil, Normal, Difícil):
  - *Rema el bote*: remadas con los brazos para avanzar.
  - *Toca la luz*: tocar luces que aparecen en pantalla.
  - *Sigue el círculo*: seguir trayectorias con la mano.
- **Sesión guiada**: secuencia de los tres minijuegos con instrucciones, descansos y un resumen final.
- **Selección de participantes** por alias, con mano activa configurable.
- **Panel de estadísticas** con el historial de resultados por participante.
- **Panel de operador** (tecla F1) para gestionar participantes, accesibilidad y exportar los datos a CSV.
- **Almacenamiento local** en un archivo `datos.json`, sin conexión a internet.

## Requisitos

- Windows
- Cámara web
- Unity 2022.3.62f3 (solo para abrir o compilar el proyecto)

## Cómo abrir el proyecto

1. Clona el repositorio: https://github.com/Jose2302-HS/Sistema-Interactivo-Para-Estimulacion-Motriz-En-Adultos-Mayores.git
2. En Unity Hub, usa **Add > Add project from disk** y selecciona la carpeta clonada.
3. Abre el proyecto con la versión 2022.3.62f3. La primera carga tarda varios minutos.

El código propio está en `Assets/_Project/`.

## Créditos

Este proyecto utiliza:

- **[MediaPipe Unity Plugin](https://github.com/homuler/MediaPipeUnityPlugin)**, de homuler, que permite usar MediaPipe en Unity. Licencia MIT. Se incluye como paquete en `Packages/com.github.homuler.mediapipe`, junto con su aviso de licencia.
- **[MediaPipe](https://github.com/google-ai-edge/mediapipe)**, de Google, para la detección de postura. Licencia Apache 2.0.
