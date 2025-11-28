# Quick Start Guide

## Running the Application

1. **Navigate to the project directory:**
   ```bash
   cd /Users/ivandespot/dev/BookStore
   ```

2. **Build the project:**
   ```bash
   dotnet build
   ```

3. **Run the application:**
   ```bash
   dotnet run
   ```

4. **Open your browser:**
   - Navigate to: `https://localhost:5001` or `http://localhost:5000`

## Step-by-Step Wizard Usage

### Step 1: Connect to Weaviate

1. Enter your Weaviate URL:
   - Cloud: `my-cluster.weaviate.cloud` or `https://my-cluster.weaviate.cloud`
   - Local: `localhost:8080` or `http://localhost:8080`
   - **Note:** Scheme (http:// or https://) is optional - defaults to https:// if not specified
2. Enter your Weaviate API Key (optional for localhost)
3. **Important:** Add the OpenAI API Key header for Generative search:
   - Key: `X-OpenAI-Api-Key`
   - Value: `your-openai-api-key`
4. Click "Connect & Test"

Once connected successfully, Step 2 will be enabled.

### Step 2: Create Book Collection

Click "Create Book Collection" to create the schema in Weaviate.

The collection includes:
- Vectorized fields: title, authors, publisher
- Metadata fields: ratings, ISBN, publication date, etc.

### Step 3: Import Books

Click "Import Data" to load the first 100 books from `books.csv`.

The import process:
- Reads the CSV file
- Limits to 100 rows maximum
- Batch inserts in chunks of 50 for optimal performance

### Step 4: Search Books

1. Enter a search query (e.g., "fantasy adventure", "science fiction")
2. Select a search mode:
   - **Similarity**: Semantic vector search using NearText
   - **Keyword**: BM25 keyword matching
   - **Hybrid**: Combined vector + keyword (alpha=0.5)
   - **Generative**: RAG-based search with AI summaries (requires OpenAI key)
3. Click "Search"

Results will display:
- Book title and authors
- Average rating
- Publisher
- Score/Distance metrics
- AI-generated summary (Generative mode only)

## Example Queries

### Similarity Search
- "magic and wizards"
- "adventure in space"
- "classic literature"

### Keyword Search
- "Harry Potter"
- "Douglas Adams"
- "Scholastic"

### Hybrid Search
- "science fiction galaxy"
- "fantasy magic school"

### Generative Search (RAG)
- "books about adventure" - Get AI summaries
- "science fiction novels" - Get AI-generated descriptions

## Troubleshooting

### Connection Issues
- Verify your Weaviate URL is correct
- Check your API key is valid
- Ensure your Weaviate instance is running

### Generative Search Not Working
- Ensure you added the `X-OpenAI-Api-Key` header in Step 1
- Verify your OpenAI API key is valid and has credits

### Import Fails
- Ensure `books.csv` exists in the project root
- Check file has the correct header format
- Verify CSV is not corrupted

## Architecture Notes

- **No appsettings.json config**: All Weaviate configuration is dynamic via the UI
- **Session-based clients**: Each connection creates a new client stored by session ID
- **Strict 100-row limit**: Import is hardcoded to maximum 100 rows
- **Pure Weaviate C# syntax**: All code follows the patterns from `/syntax` examples
