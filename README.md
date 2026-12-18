# TubeMind AI: YouTube URL → RapidAPI transcript → RAG

**Complete Angular 20 + ASP.NET Core 10 controller-based solution.** 

![Architecture diagram](docs/architecture.png)

The architecture diagram illustrates the cloud RAG services; 


## 1. Architecture and data flow

**Ingestion**

1. User enters `https://www.youtube.com/watch?v=1M3Vdl6DRkU` in Angular hosted on Cloudflare Pages.
2. Angular sends `{ "youTubeUrl": "..." }` to ASP.NET Core on Google Cloud Run.
3. Backend validates YouTube hostname and 11-character ID.
4. `RapidApiTranscriptProvider` calls `GET https://get-youtube-transcript.p.rapidapi.com/transcript?video_id=1M3Vdl6DRkU&format=json`, adding `X-RapidAPI-Key` and `X-RapidAPI-Host` headers.
5. Backend parses timed cues, chunks text, calls Gemini Embedding API (768 dimensions).
6. Backend stores original timed cues in Cloudflare R2, text/timestamps in Cloudflare D1, vectors in Cloudflare Vectorize.
7. Angular displays the embedded video and enables Q&A.

**Question answering**

1. Angular sends video ID and question to ASP.NET Core.
2. Gemini creates question embedding; Vectorize searches the matching video namespace.
3. D1 returns the relevant chunk texts and timestamps.
4. Gemini LLM generates a grounded answer; Angular shows answer and clickable YouTube timestamp links.

## 2. RapidAPI request and response

The code implements **exactly these request details**:

```http
GET https://get-youtube-transcript.p.rapidapi.com/transcript?video_id=1M3Vdl6DRkU&format=json
X-RapidAPI-Key: YOUR_KEY
X-RapidAPI-Host: get-youtube-transcript.p.rapidapi.com
```

The parser accepts these JSON shapes:

```json
{"transcript":[{"text":"Hello","start":0,"duration":2.5}]}
```

```json
{"data":{"transcript":[{"text":"Hello","start":0,"duration":2.5}]}}
```

Or a root array of cue objects. `docs/rapidapi-sample-response.json` . If your real API response differs, update `RapidApiTranscriptProvider.FindTranscriptArray()` accordingly.

## 3. Folder structure

- `api/TubeMind.sln`: open this in Visual Studio 2022.
- `api/TubeMind.Api/Controllers`: `VideosController`, `ChatController`.
- `api/TubeMind.Api/Services/RapidApiTranscriptProvider.cs`: third-party HTTP client and response parser.
- `api/TubeMind.Api/Helpers/YouTubeUrlParser.cs`: URL validation and video ID extraction.
- `api/TubeMind.Api/Services/TranscriptChunker.cs`: timestamp-preserving chunking.
- `api/TubeMind.Api/Services/VideoService.cs`: RAG orchestration.
- `api/TubeMind.Api/Services/GeminiService.cs`: embeddings and answer generation.
- `api/TubeMind.Api/Services/CloudflareVectorStore.cs`: vector upsert and similarity query.
- `api/TubeMind.Api/Services/D1TranscriptRepository.cs`: metadata and chunk text.
- `api/TubeMind.Api/Services/R2TranscriptObjectStore.cs`: raw timed cue storage.
- `api/TubeMind.Api/Services/Interfaces/Services.cs`: interfaces.
- `ui/src/app/app.component.html`: light lavender Angular template.
- `ui/src/app/app.component.css`: component styling.
- `ui/src/app/app.component.ts`: UI state.
- `ui/src/app/services/video-api.service.ts`: HTTP API client.
- `ui/src/environments/environment.ts`: backend public URL.
- `database/schema.sql`: D1 schema.
- `docs/architecture.png`: system diagram.

## 5. Configuration placeholders

The `api/TubeMind.Api/appsettings.json` contains placeholder values.

| Key | Description |
|---|---|
| `RapidApi__Key` | RapidAPI subscription key |
| `RapidApi__Host` | `get-youtube-transcript.p.rapidapi.com` |
| `RapidApi__BaseUrl` | `https://get-youtube-transcript.p.rapidapi.com/` |
| `Gemini__ApiKey` | Gemini key |
| `Gemini__EmbeddingModel` | Embedding model, configured for 768 dimensions |
| `Gemini__ChatModel` | Eligible Gemini chat model |
| `Cloudflare__AccountId` | Cloudflare account ID |
| `Cloudflare__ApiToken` | D1/Vectorize scoped API token |
| `Cloudflare__D1DatabaseId` | D1 database UUID |
| `Cloudflare__VectorIndex` | `tubemind-vectors` |
| `R2__AccessKeyId` | R2 S3 access key ID |
| `R2__SecretAccessKey` | R2 S3 secret |
| `R2__Bucket` | `tubemind-transcripts` |
| `FrontendOrigin` | Angular origin for CORS |

### PowerShell example

```powershell
cd api/TubeMind.Api
$env:RapidApi__Key = "YOUR_RAPIDAPI_KEY"
$env:Gemini__ApiKey = "YOUR_GEMINI_KEY"
$env:Cloudflare__AccountId = "YOUR_ACCOUNT_ID"
$env:Cloudflare__ApiToken = "YOUR_D1_VECTORIZE_TOKEN"
$env:Cloudflare__D1DatabaseId = "YOUR_DATABASE_UUID"
$env:R2__AccessKeyId = "YOUR_R2_ACCESS_KEY"
$env:R2__SecretAccessKey = "YOUR_R2_SECRET"
dotnet restore
dotnet run --urls http://localhost:5000
```

Open a second terminal:

```powershell
cd ui
npm install
npm start
```

Angular: `http://localhost:4200`; API health: `http://localhost:5000/health`.

## 6. Provision Cloudflare resources

1. Create D1 database `tubemind-db` and apply `database/schema.sql` via dashboard or `npx wrangler d1 execute tubemind-db --remote --file=database/schema.sql` from repository root.
2. Create Vectorize index `tubemind-vectors` with **768 dimensions** and cosine similarity.
3. Create R2 Standard bucket `tubemind-transcripts`.
4. Generate D1 + Vectorize scoped token and separate R2 S3 credentials.
5. Configure backend settings. API calls fail until credentials/resources are valid.

## 7. Deploy to Google Cloud Run and Cloudflare Pages

**Backend**: From `api/TubeMind.Api`, use the included Dockerfile and deploy:

```bash
gcloud run deploy tubemind-api --source . --region asia-south1 --allow-unauthenticated --min-instances 0 --max-instances 1 --memory 512Mi
```

Configure all backend environment variables in Cloud Run. Set `FrontendOrigin` to your Pages HTTPS URL. Billing must be enabled for Cloud Run; monitor usage and quotas. `--allow-unauthenticated` is **not safe for unrestricted public AI usage** without stronger protection.

**Frontend**: Set `ui/src/environments/environment.ts` to `https://YOUR_CLOUD_RUN_URL/api`. Connect GitHub to Cloudflare Pages with root directory `ui`, build command `npm run build`, and output directory `dist/tubemind-ui/browser` (verify output after build).

## 8. API contracts

`POST /api/videos/index`:

```json
{"youTubeUrl":"https://www.youtube.com/watch?v=1M3Vdl6DRkU"}
```

Success:

```json
{"videoId":"1M3Vdl6DRkU","chunkCount":12,"message":"Transcript fetched and indexed successfully."}
```

`chunkCount` above is an **illustrative value**, not the actual count for the video.

`POST /api/chat/ask`:

```json
{"videoId":"1M3Vdl6DRkU","question":"What is the main topic?"}
```


## 10. Official service references

- [Cloudflare Vectorize REST API](https://developers.cloudflare.com/api/vectorize/vectors/methods/upsert/)
- [Cloudflare D1 REST API](https://developers.cloudflare.com/api/go/resources/d1/)
- [Cloudflare R2 .NET SDK](https://developers.cloudflare.com/r2/examples/aws/aws-sdk-net/)
- [Google Cloud Run deployment](https://docs.cloud.google.com/run/docs/deploying-source-code)
- [Cloudflare Pages build configuration](https://developers.cloudflare.com/pages/configuration/build-configuration/)
