# Local Camera & Frigate Testing (No Real Cameras Needed)

This setup lets you loop a local `.mp4` video as a real **RTSP-over-TCP** camera stream so you can test Frigate, live viewing, and event detection exactly like real IP cameras.

## 1. Start MediaMTX, Mosquitto, and Frigate
From the repo root (`MonitoringSystem/`):
```powershell
docker compose up -d
```

- Frigate UI & API: `http://localhost:5050` (mapped to 5050 so it doesn't conflict with the .NET API on port 5000)
- MediaMTX RTSP server: `rtsp://localhost:8554`
- Mosquitto MQTT broker: `localhost:1883`

## 2. Stream a Recorded Video as `lab1_cam1` (RTSP/TCP)
Pick any `.mp4` video (ideally with people walking so Frigate detects `person` events) and run:
```powershell
ffmpeg -re -stream_loop -1 -i path\to\sample.mp4 -c copy -f rtsp -rtsp_transport tcp rtsp://localhost:8554/lab1_cam1
```
Keep this terminal open while testing.

## 3. Add the Virtual Camera in Your .NET API
Call `POST /Camera/create` (via Swagger or Postman):
```json
{
  "name": "Lab 1 Camera 1",
  "frigateName": "lab1_cam1",
  "rtspUrl": "rtsp://mediamtx:8554/lab1_cam1",
  "channel": 1,
  "password": "dev-dummy-password",
  "useTcp": true,
  "labId": 1
}
```
> When `RtspUrl` has no username (like local MediaMTX), the password is kept encrypted in SQL Server and is not injected into the URL. For real IP cameras, use `rtsp://admin@192.168.1.10:554/stream` and the generator injects the decrypted password automatically.

## 4. Sync Frigate Config & Watch the Stream
1. Preview or write config from your DB:
   - `GET /Camera/frigate/config-preview`
   - `POST /Camera/frigate/sync-config`
2. Restart Frigate to load any changes:
   ```powershell
   docker compose restart frigate
   ```
3. Get stream URLs from your API:
   - `GET /Camera/1/stream-info`
4. Open `http://localhost:5050` to watch the live stream and see detected events + snapshots + clips.
