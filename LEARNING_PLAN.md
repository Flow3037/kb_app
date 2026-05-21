# KB App — Learning Plan

**Stack:** Flutter (Desktop/Windows) + go_router + Riverpod + Dio | .NET Web API + SQLite  
**Target:** Windows desktop app  
**Starting point:** Some programming experience, new to Flutter, Dart, and .NET  

---

## The Big Picture

You're building two separate programs that talk to each other:

```
┌─────────────────────────────┐        HTTP         ┌──────────────────────┐
│   Flutter Desktop App       │ ◄─────────────────► │   .NET Web API       │
│   (what the user sees)      │   GET/POST/PUT/DEL   │   (data + logic)     │
└─────────────────────────────┘                      └──────────┬───────────┘
                                                                │
                                                         ┌──────▼───────┐
                                                         │   SQLite DB  │
                                                         └──────────────┘
```

**Suggested order:** Build the .NET backend first (it's simpler to start), then build the Flutter UI on top of it.

---

## Phase 0 — Enable Windows Desktop in Flutter

Flutter doesn't build for Windows by default on a fresh install. Run this once:

```bash
flutter config --enable-windows-desktop
flutter create --platforms=windows .
```

To run on desktop:
```bash
flutter run -d windows
```

Verify it works — you should see the default counter app open as a native Windows window.

---

## Phase 1 — Dart Crash Course (the language Flutter uses)

You only need these fundamentals. Don't go deeper than this before writing UI code.

```dart
// Variables — Dart is strongly typed
String title = 'My Document';
int count = 5;
bool isSaved = false;
List<String> folders = ['Work', 'Personal'];

// Functions
String formatTitle(String raw) {
  return raw.trim().toUpperCase();
}

// Classes — Dart is object-oriented
class Document {
  final String id;
  final String title;
  String content;

  Document({required this.id, required this.title, this.content = ''});

  // Factory constructor — used to build a Document from JSON
  factory Document.fromJson(Map<String, dynamic> json) => Document(
    id: json['id'],
    title: json['title'],
    content: json['content'] ?? '',
  );

  // Convert Document back to JSON for sending to the API
  Map<String, dynamic> toJson() => {
    'id': id,
    'title': title,
    'content': content,
  };
}

// Null safety — Dart forces you to handle possible nulls
String? maybeTitle;           // can be null
String title = maybeTitle ?? 'Untitled';  // use fallback if null

// async/await — for HTTP calls (you'll use this a lot)
Future<Document> fetchDocument(String id) async {
  final response = await dio.get('/documents/$id');
  return Document.fromJson(response.data);
}
```

**Time box:** 1–2 hours max on Dart basics. Start writing Flutter code as soon as possible.

---

## Phase 2 — Build the .NET Backend First

### Setup

1. Install [.NET 8 SDK](https://dotnet.microsoft.com/download)
2. In your internship folder, create the backend:

```bash
dotnet new webapi -n KbApi
cd KbApi
dotnet add package Microsoft.EntityFrameworkCore.Sqlite
dotnet add package Microsoft.EntityFrameworkCore.Design
```

### Project structure (inside `KbApi/`)

```
KbApi/
├── Models/
│   └── Document.cs          # Data model
├── Data/
│   └── AppDbContext.cs       # Database context
├── Controllers/
│   └── DocumentsController.cs  # API endpoints
└── Program.cs               # App startup
```

### Step 2.1 — The Document model

`Models/Document.cs`:
```csharp
namespace KbApi.Models;

public class Document
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Title { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;   // e.g. "Work/Notes"
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
```

### Step 2.2 — The database context

`Data/AppDbContext.cs`:
```csharp
using Microsoft.EntityFrameworkCore;
using KbApi.Models;

namespace KbApi.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Document> Documents { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.Entity<Document>()
            .HasIndex(d => d.Path);   // fast folder lookups
    }
}
```

### Step 2.3 — Wire up SQLite in Program.cs

Replace the contents of `Program.cs` with:
```csharp
using Microsoft.EntityFrameworkCore;
using KbApi.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlite("Data Source=kb.db"));

builder.Services.AddControllers();
builder.Services.AddCors(opt =>
    opt.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

// Auto-create the database on startup
using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();

app.UseCors();
app.MapControllers();
app.Run("http://localhost:5000");
```

### Step 2.4 — The API Controller

`Controllers/DocumentsController.cs`:
```csharp
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using KbApi.Data;
using KbApi.Models;

namespace KbApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DocumentsController : ControllerBase
{
    private readonly AppDbContext _db;
    public DocumentsController(AppDbContext db) => _db = db;

    // GET /api/documents
    [HttpGet]
    public async Task<IActionResult> GetAll()
        => Ok(await _db.Documents.ToListAsync());

    // GET /api/documents/{id}
    [HttpGet("{id}")]
    public async Task<IActionResult> GetOne(string id)
    {
        var doc = await _db.Documents.FindAsync(id);
        return doc is null ? NotFound() : Ok(doc);
    }

    // POST /api/documents
    [HttpPost]
    public async Task<IActionResult> Create(Document doc)
    {
        doc.Id = Guid.NewGuid().ToString();
        doc.CreatedAt = doc.UpdatedAt = DateTime.UtcNow;
        _db.Documents.Add(doc);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetOne), new { id = doc.Id }, doc);
    }

    // PUT /api/documents/{id}
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, Document updated)
    {
        var doc = await _db.Documents.FindAsync(id);
        if (doc is null) return NotFound();
        doc.Title = updated.Title;
        doc.Content = updated.Content;
        doc.Path = updated.Path;
        doc.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(doc);
    }

    // DELETE /api/documents/{id}
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        var doc = await _db.Documents.FindAsync(id);
        if (doc is null) return NotFound();
        _db.Documents.Remove(doc);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
```

### Test the backend

```bash
dotnet run
```

Open your browser to `http://localhost:5000/api/documents` — you should get `[]` (empty list). Backend is working.

---

## Phase 3 — Flutter Frontend

### Setup

Create your Flutter project alongside the backend:

```bash
flutter create kb_app
cd kb_app
flutter config --enable-windows-desktop
```

Add these to `pubspec.yaml` under `dependencies`:
```yaml
  go_router: ^17.2.3
  flutter_riverpod: ^3.0.2
  dio: ^5.8.0
  flutter_markdown_plus: ^1.0.0
```

Run `flutter pub get`.

### Project structure (inside `lib/`)

```
lib/
├── main.dart
├── router.dart
├── models/
│   └── document.dart
├── services/
│   └── api_service.dart
├── providers/
│   └── document_provider.dart
└── screens/
    └── home_screen.dart
```

### Step 3.1 — Data model

`lib/models/document.dart`:
```dart
class Document {
  final String id;
  final String title;
  final String path;
  String content;

  Document({
    required this.id,
    required this.title,
    required this.path,
    this.content = '',
  });

  factory Document.fromJson(Map<String, dynamic> json) => Document(
    id: json['id'],
    title: json['title'],
    path: json['path'] ?? '',
    content: json['content'] ?? '',
  );

  Map<String, dynamic> toJson() => {
    'title': title,
    'path': path,
    'content': content,
  };
}
```

### Step 3.2 — API service (Dio)

`lib/services/api_service.dart`:
```dart
import 'package:dio/dio.dart';
import '../models/document.dart';

class ApiService {
  final Dio _dio = Dio()
    ..options.baseUrl = 'http://localhost:5000/api';

  Future<List<Document>> getDocuments() async {
    final res = await _dio.get('/documents');
    return (res.data as List).map((j) => Document.fromJson(j)).toList();
  }

  Future<Document> getDocument(String id) async {
    final res = await _dio.get('/documents/$id');
    return Document.fromJson(res.data);
  }

  Future<Document> createDocument(String title, String path) async {
    final res = await _dio.post('/documents', data: {
      'title': title,
      'path': path,
      'content': '',
    });
    return Document.fromJson(res.data);
  }

  Future<void> saveDocument(Document doc) async {
    await _dio.put('/documents/${doc.id}', data: doc.toJson());
  }

  Future<void> deleteDocument(String id) async {
    await _dio.delete('/documents/$id');
  }
}
```

### Step 3.3 — State management (Riverpod)

`lib/providers/document_provider.dart`:
```dart
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_riverpod/legacy.dart';  // StateProvider moved to legacy in Riverpod 3.0
import '../models/document.dart';
import '../services/api_service.dart';

final apiServiceProvider = Provider((ref) => ApiService());

// All documents (for the left panel directory)
final documentsProvider = FutureProvider<List<Document>>((ref) {
  return ref.watch(apiServiceProvider).getDocuments();
});

// Which document ID is currently selected
final selectedDocIdProvider = StateProvider<String?>((ref) => null);

// The full content of the selected document
final currentDocProvider = FutureProvider<Document?>((ref) async {
  final id = ref.watch(selectedDocIdProvider);
  if (id == null) return null;
  return ref.watch(apiServiceProvider).getDocument(id);
});
```

### Step 3.4 — Routing

`lib/router.dart`:
```dart
import 'package:go_router/go_router.dart';
import 'screens/home_screen.dart';

final router = GoRouter(
  routes: [
    GoRoute(path: '/', builder: (context, state) => const HomeScreen()),
  ],
);
```

`lib/main.dart`:
```dart
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'router.dart';

void main() {
  runApp(const ProviderScope(child: KbApp()));
}

class KbApp extends StatelessWidget {
  const KbApp({super.key});

  @override
  Widget build(BuildContext context) {
    return MaterialApp.router(
      routerConfig: router,
      title: 'Knowledge Base',
      debugShowCheckedModeBanner: false,
    );
  }
}
```

### Step 3.5 — The main screen

`lib/screens/home_screen.dart`:
```dart
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_markdown_plus/flutter_markdown_plus.dart';
import '../providers/document_provider.dart';

class HomeScreen extends ConsumerWidget {
  const HomeScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    return Scaffold(
      body: Row(
        children: [
          SizedBox(width: 280, child: const _DirectoryPanel()),
          const VerticalDivider(width: 1, thickness: 1),
          const Expanded(child: _DocumentPanel()),
        ],
      ),
    );
  }
}

class _DirectoryPanel extends ConsumerWidget {
  const _DirectoryPanel();

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final docsAsync = ref.watch(documentsProvider);

    return Column(
      children: [
        Padding(
          padding: const EdgeInsets.all(8.0),
          child: Row(
            children: [
              const Text('Documents', style: TextStyle(fontWeight: FontWeight.bold)),
              const Spacer(),
              IconButton(
                icon: const Icon(Icons.add),
                onPressed: () {
                  // TODO: create document dialog
                },
              ),
            ],
          ),
        ),
        const Divider(height: 1),
        Expanded(
          child: docsAsync.when(
            loading: () => const Center(child: CircularProgressIndicator()),
            error: (e, _) => Center(child: Text('Error: $e')),
            data: (docs) => ListView.builder(
              itemCount: docs.length,
              itemBuilder: (context, i) {
                final doc = docs[i];
                final isSelected = ref.watch(selectedDocIdProvider) == doc.id;
                return ListTile(
                  selected: isSelected,
                  leading: const Icon(Icons.description_outlined),
                  title: Text(doc.title),
                  subtitle: Text(doc.path, style: const TextStyle(fontSize: 11)),
                  onTap: () => ref.read(selectedDocIdProvider.notifier).state = doc.id,
                );
              },
            ),
          ),
        ),
      ],
    );
  }
}

class _DocumentPanel extends ConsumerWidget {
  const _DocumentPanel();

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final docAsync = ref.watch(currentDocProvider);

    return docAsync.when(
      loading: () => const Center(child: CircularProgressIndicator()),
      error: (e, _) => Center(child: Text('Error: $e')),
      data: (doc) {
        if (doc == null) {
          return const Center(child: Text('Select a document from the left panel'));
        }
        return Markdown(data: doc.content);
      },
    );
  }
}
```

---

## Day-by-Day Checklist

| Day | Goal | Done? |
|-----|------|-------|
| 1 | `flutter run -d windows` shows default app | [ ] |
| 2 | .NET backend running, `GET /api/documents` returns `[]` | [ ] |
| 3 | Two-panel Flutter layout visible (hardcoded text is fine) | [ ] |
| 4 | Directory panel lists real documents from backend | [ ] |
| 5 | Clicking a document shows its markdown content in right panel | [ ] |
| 6 | Create new document (dialog + POST) | [ ] |
| 7 | Edit document (TextEditor + Save button + PUT) | [ ] |
| 8 | Delete document | [ ] |
| 9 | Nested folder view in directory panel | [ ] |
| 10+ | Stage 2: Version history | [ ] |

---

## Key Concepts Quick Reference

| Concept | What it means in this app |
|---------|--------------------------|
| `ConsumerWidget` | A Flutter widget that can read Riverpod providers |
| `ref.watch(x)` | Read a provider and rebuild when it changes |
| `ref.read(x)` | Read a provider once without subscribing (use in callbacks) |
| `FutureProvider` | A provider that holds async data (your API calls) |
| `StateProvider` | A provider that holds simple mutable state (selected doc ID) |
| `ref.invalidate(x)` | Force a provider to refetch (use after save/create/delete) |
| `context.go('/path')` | Navigate to a route with go_router |

---

## Stage 2 Preview (Version History)

When you get to Stage 2, you'll add:
- Backend: `DocumentVersions` table (id, documentId, content, savedAt)
- Backend: `GET /api/documents/{id}/versions` and `POST /api/documents/{id}/restore/{versionId}`
- Frontend: Version history panel, restore button

---

## Stage 3 Preview (Multi-user)

When you get to Stage 3, you'll add:
- Backend: JWT authentication (`/api/auth/login`, `/api/auth/register`)
- Frontend: Login screen, token stored locally, sent in Dio headers

---

*Last updated: 2026-05-21*
