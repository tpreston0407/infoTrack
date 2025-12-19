# Book Search Application

An AI-powered book search application that uses natural language queries to find books via the Open Library API. The system extracts structured information from user queries using Google's Gemini AI and returns ranked, relevant results.

---

## Setup and Running Instructions

### Prerequisites
- .NET 8 SDK
- Node.js 16+ and npm
- Gemini API Key ([Get one free](https://makersuite.google.com/app/apikey))

### Backend Setup

1. **Configure API Key**
   ```bash
   cd BookSearch.API/API
   ```

   Edit `appsettings.json`:
   ```json
   {
     "Gemini": {
       "ApiKey": "YOUR_GEMINI_API_KEY_HERE"
     }
   }
   ```

2. **Install Dependencies**
   ```bash
   dotnet restore
   ```

3. **Run the API**
   ```bash
   dotnet run
   ```

   API typically starts at `https://localhost:7001`

### Frontend Setup

1. **Install Dependencies**
   ```bash
   cd BookSearch.UI/book-search-ui
   npm install
   ```

2. **Configure API URL**

   Create `.env`:
   ```env
   REACT_APP_API_URL=https://localhost:7001
   ```

   You may need to change the port to match what the API is actually using.

3. **Run the App**
   ```bash
   npm start
   ```

   UI typically opens at `http://localhost:3000`

   NOTE: if the UI runs on another port, you will have to change the CorsOrigins
   setting in the appSettings.json file in the API project to include your url and port.

---

## Implementation Overview

### Architecture

**Frontend**: React 18 single-page application with Bootstrap 5 styling. Deployed as a static web app.

**Backend**: .NET 8 Web API with three-layer architecture:
- **API Layer**: Controllers and routing
- **Service Layer**: Business logic (AI, matching, Open Library integration)
- **Domain Layer**: DTOs and models

The API is stateless and horizontally scalable.

### Technologies/Libraries

**Backend**:
- .NET 8 Web API
- Google.GenAI (Gemini AI SDK)
- YamlDotNet (prompt management)
- HttpClient (Open Library integration)

**Frontend**:
- React 18
- Bootstrap 5
- Axios (HTTP client)
- JavaScript ES6+

### API Endpoints

```
POST /api/books/search
Body: { "query": "search text" }
Response: { "success": true, "matches": [...], "queryInfo": {...} }
```

---

## Assumptions/Design Decisions

- **5 results maximum**: Balances quality vs. overwhelming users
- **200 character query limit**: Prevents excessive AI token usage
- **Matching/Ranking using AI vs in-memory code**: Simpler maintenance than complex scoring algorithms


### Design Choices

**Prompts as YAML files**: Easier to tune and version control than hardcoded strings.

**Enrichment after ranking**: Fetch detailed work/author info only for top 5 results to minimize API calls.

**Contributor support**: Distinguishes primary authors from illustrators/editors in matching hierarchy.


---

## Feature Description

### Search Flow

1. **Query Extraction** (AI)
   - User submits natural language query
   - Gemini extracts: title, author, keywords (year, edition type, subjects)

2. **Open Library Search**
   - **Structured search**: Uses extracted fields (`title:hobbit author:tolkien`)
   - **Fallback**: Plain text search if structured returns no results
   - Retrieves up to 20 initial candidates

3. **Matching & Ranking** (AI or Traditional)

   **AI Matching**:
   - Analyzes all results for relevance to original query
   - Generates explanations for each match
   - Returns ranked list with reasons

4. **Enrichment**
   - Fetches work details from `/works/{id}.json`
   - Fetches author details from `/authors/{id}.json`
   - Populates cover images, URLs, complete metadata

5. **Response**
   - Returns top 5 matches with full details
   - Includes AI-extracted query info for transparency

### AI Prompt Management

**Location**: `BookSearch.Services/Plugins/*.yaml`

**Prompts**:
- `extraction.yaml` - Query information extraction
- `ai-matching.yaml` - Result matching and ranking with explanations
- `explanation.yaml` - Individual match explanation (used for in-memory matching)

**PromptLoader**: Custom service that loads, caches, and renders prompts with `{{variable}}` substitution.

### Book Search UI

**Features**:
- Natural language search input
- Example query suggestions
- AI query analysis display (expandable)
- Book result cards with:
  - Rank badges
  - Cover images
  - Title, author, publication year
  - AI-generated match explanation
  - Links to Open Library
- Error handling with user-friendly messages
- Responsive design (mobile, tablet, desktop)

**State Management**: React hooks (useState, useRef)

**API Integration**: Centralized service layer (`src/api/`) with typed models

---

## Testing Strategy

### Current Testing

**Manual Testing**: Validated various search queries against expected results from Open Library.

**Postman Collection**: API test scenarios covering happy paths, edge cases, and error conditions.

**Comparison Testing**: Verified AI matching vs. in-memory matching for accuracy and speed.

### Planned Testing (with more time)

**Integration Tests**: Golden dataset with known-good query/result pairs. Run automated tests comparing API responses against expected results.

**Quality Metrics**: Calculate precision (relevance of returned results), recall (finding the right book), and top-1 accuracy (best match is ranked first).

**A/B Testing**: Compare AI vs. in-memory matching in production with real user queries.


---

## Future Improvements

- **Caching layer**: Redis for frequent queries and Open Library responses
- **Rate limiting**: Protect against abuse and API quota exhaustion
- **Token usage monitoring**: Track and alert on AI API costs
- **Model selection per task**: Use cheaper models for extraction, premium for matching
- **Unit tests**: Comprehensive test coverage for services
- **Integration tests**: Automated golden dataset validation
- **Monitoring**: Application Insights or similar for production telemetry
- **Error tracking**: Sentry or similar for exception monitoring

---

## Notes

**Gemini API**: Currently uses `gemini-2.0-flash-image` model. Update `Gemini:Model` in `appsettings.json` if you want to use a different model.

**CORS**: API configured to allow `http://localhost:3000 and http://localhost:3001` by default. Update `CorsOrigins` in `appsettings.json` as needed.

**HTTPS**: Development uses self-signed certificates. Run `dotnet dev-certs https --trust` if needed.
