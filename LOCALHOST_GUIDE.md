# Using WeaviateBookstore with Localhost

## Quick Start with Local Weaviate

### 1. Start Local Weaviate Instance

The easiest way to run Weaviate locally is using Docker:

```bash
docker run -d \
  -p 8080:8080 \
  -p 50051:50051 \
  -e QUERY_DEFAULTS_LIMIT=25 \
  -e AUTHENTICATION_ANONYMOUS_ACCESS_ENABLED=true \
  -e PERSISTENCE_DATA_PATH='/var/lib/weaviate' \
  -e DEFAULT_VECTORIZER_MODULE='none' \
  -e CLUSTER_HOSTNAME='node1' \
  weaviate/weaviate:latest
```

This starts Weaviate on:
- REST API: `http://localhost:8080`
- gRPC: `localhost:50051`

### 2. Connect from WeaviateBookstore

#### Option A: Without Authentication (Default)

1. Open WeaviateBookstore in your browser
2. In Step 1, use these settings:
   - **Weaviate URL**: `http://localhost:8080`
   - **API Key**: Leave empty
   - **Headers**: Leave empty (or add OpenAI key if you want generative search)
3. Click "Connect & Test"

#### Option B: With Authentication

If your local Weaviate requires authentication:

```bash
docker run -d \
  -p 8080:8080 \
  -p 50051:50051 \
  -e AUTHENTICATION_APIKEY_ENABLED=true \
  -e AUTHENTICATION_APIKEY_ALLOWED_KEYS='your-secret-key' \
  -e AUTHENTICATION_APIKEY_USERS='admin' \
  weaviate/weaviate:latest
```

Then in WeaviateBookstore:
- **Weaviate URL**: `http://localhost:8080`
- **API Key**: `your-secret-key`

### 3. Supported URL Formats

The application automatically handles these localhost URL formats:

✅ `http://localhost:8080` - Default REST port
✅ `http://localhost:8081` - Custom REST port
✅ `http://127.0.0.1:8080` - IP address format
✅ `http://0.0.0.0:8080` - All interfaces
✅ `http://localhost` - Uses default port 8080

### 4. Port Configuration

The application intelligently determines ports:

| REST Port Specified | gRPC Port Used | Use Case |
|---------------------|----------------|----------|
| 8080 (default)      | 50051 (default)| Standard Weaviate |
| Custom port         | REST + 1000    | Custom setup |
| No port specified   | 8080 (REST)    | Default behavior |

Examples:
- `http://localhost:8080` → REST: 8080, gRPC: 50051
- `http://localhost:9090` → REST: 9090, gRPC: 10090
- `http://localhost` → REST: 8080, gRPC: 50051

### 5. Complete Local Setup Example

**Step-by-step:**

```bash
# 1. Start Weaviate with Docker
docker run -d \
  --name weaviate-local \
  -p 8080:8080 \
  -p 50051:50051 \
  -e AUTHENTICATION_ANONYMOUS_ACCESS_ENABLED=true \
  -e PERSISTENCE_DATA_PATH='/var/lib/weaviate' \
  -e DEFAULT_VECTORIZER_MODULE='none' \
  -e ENABLE_MODULES='' \
  -e CLUSTER_HOSTNAME='node1' \
  weaviate/weaviate:latest

# 2. Verify Weaviate is running
curl http://localhost:8080/v1/.well-known/ready

# 3. Start WeaviateBookstore
cd /Users/ivandespot/dev/BookStore
dotnet run

# 4. Open browser to https://localhost:5001
# 5. Use: http://localhost:8080 (no API key needed)
```

### 6. Troubleshooting

#### "Connection failed" Error

**Check if Weaviate is running:**
```bash
curl http://localhost:8080/v1/.well-known/ready
```

Expected response: `true`

**Check Docker container:**
```bash
docker ps | grep weaviate
docker logs weaviate-local
```

#### "Port already in use" Error

Check what's using port 8080:
```bash
# macOS/Linux
lsof -i :8080

# Windows
netstat -ano | findstr :8080
```

Use a different port:
```bash
docker run -d -p 8081:8080 -p 50052:50051 ... weaviate/weaviate:latest
```

Then connect with: `http://localhost:8081`

#### gRPC Connection Issues

The application automatically calculates the gRPC port:
- If REST is 8080, gRPC uses 50051 (Weaviate default)
- For other ports, gRPC = REST + 1000

If you have a custom gRPC port, ensure Docker maps it correctly:
```bash
docker run -d -p 8080:8080 -p 50051:50051 ...
```

### 7. Adding OpenAI for Local Testing

To test Generative search with localhost:

1. In Step 1, add an additional header:
   - **Key**: `X-OpenAI-Api-Key`
   - **Value**: `sk-...` (your OpenAI API key)
2. Connect to localhost as usual
3. In Step 4, select "Generative (RAG)" mode

### 8. Docker Compose Setup (Advanced)

Create `docker-compose.yml`:

```yaml
version: '3.4'
services:
  weaviate:
    image: weaviate/weaviate:latest
    ports:
      - "8080:8080"
      - "50051:50051"
    environment:
      QUERY_DEFAULTS_LIMIT: 25
      AUTHENTICATION_ANONYMOUS_ACCESS_ENABLED: 'true'
      PERSISTENCE_DATA_PATH: '/var/lib/weaviate'
      DEFAULT_VECTORIZER_MODULE: 'none'
      CLUSTER_HOSTNAME: 'node1'
    volumes:
      - weaviate_data:/var/lib/weaviate

volumes:
  weaviate_data:
```

Start with:
```bash
docker-compose up -d
```

### 9. Common Local Development Scenarios

#### Scenario 1: Pure Local Development
- Weaviate: `http://localhost:8080`
- No authentication
- No external API keys
- Perfect for testing the Book collection and non-generative searches

#### Scenario 2: Local with OpenAI
- Weaviate: `http://localhost:8080`
- Add header: `X-OpenAI-Api-Key`
- Test all 4 search modes including RAG

#### Scenario 3: Hybrid (Local Weaviate + Cloud Services)
- Weaviate: `http://localhost:8080`
- Add headers for cloud AI services (OpenAI, Cohere, etc.)
- Full feature testing

### 10. Performance Tips for Local Development

**Fast Import:**
- Local Weaviate typically handles imports faster
- 100 books import in ~2-5 seconds locally
- No network latency

**Search Performance:**
- Similarity/Vector search: Very fast (<50ms)
- BM25 search: Extremely fast (<10ms)
- Hybrid: Fast (<100ms)
- Generative: Depends on OpenAI API latency

### 11. Switching Between Local and Cloud

The application makes it easy to switch:

**From Cloud to Local:**
1. Stop current session or refresh page
2. Enter `http://localhost:8080` in Step 1
3. Remove or keep API keys as needed

**From Local to Cloud:**
1. Refresh page or start new session
2. Enter cloud URL (e.g., `https://my-cluster.weaviate.cloud`)
3. Add Weaviate API key
4. Add any additional headers

No code changes needed - it's all dynamic! 🎉

### 12. Verifying the Setup

After connecting, you should see:
- ✅ Step 1: Green checkmark with "Connected successfully"
- ✅ Step 2: Button enabled
- ✅ Create collection succeeds
- ✅ Import shows "Imported 100 books successfully"
- ✅ All search modes return results

### Need Help?

**Check Weaviate Status:**
```bash
curl http://localhost:8080/v1/meta
```

**Check Collections:**
```bash
curl http://localhost:8080/v1/schema
```

**Check if Books Imported:**
```bash
curl "http://localhost:8080/v1/objects?class=Book&limit=5"
```
