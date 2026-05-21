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
