import 'dart:async';
import 'dart:convert';

import 'package:flutter/foundation.dart';
import 'package:get/get.dart';
import '../common.dart';
import '../common/hbbs/hbbs.dart';
import '../models/platform_model.dart';
import '../utils/http_service.dart' as http;
import 'peer_model.dart';
import 'reach_device_ownership.dart';

enum DirectoryStatus { signedOut, publicService, loading, ready, unavailable }

/// Only an account directory response can populate the sidebar. Results live in
/// memory for one authenticated session. Device codes and OS usernames are not identities.
class ReachDeviceDirectory extends ChangeNotifier {
  DirectoryStatus status = DirectoryStatus.signedOut;
  List<Peer> _devices = const [];
  (String, String, String)? _scope;
  int _generation = 0;
  Timer? _poll;
  Worker? _login;
  bool _closed = false;

  String get pinScope =>
      base64Url.encode(utf8.encode(jsonEncode([_scope?.$3, _account])));
  String get _account => gFFI.userModel.userName.value;
  String get _token => bind.mainGetLocalOption(key: 'access_token');
  List<Peer> get devices =>
      _scope?.$1 == _account && _scope?.$2 == _token ? _devices : const [];

  void start() {
    _login = ever(gFFI.userModel.userName, (_) => refresh());
    _poll = Timer.periodic(const Duration(minutes: 1), (_) => refresh());
    refresh();
  }

  Future<void> refresh() async {
    final generation = ++_generation;
    final account = _account;
    final token = _token;
    bool current() =>
        !_closed &&
        generation == _generation &&
        account == _account &&
        token == _token;
    if (_scope?.$1 != account || _scope?.$2 != token) {
      _scope = null;
      _devices = const [];
      status = token.isEmpty || account.isEmpty
          ? DirectoryStatus.signedOut
          : DirectoryStatus.loading;
      notifyListeners();
    }
    if (token.isEmpty || account.isEmpty) return;
    try {
      final api = await bind.mainGetApiServer();
      if (!current()) return;
      final scope = (account, token, api);
      if (_scope != scope) {
        _scope = scope;
        _devices = const [];
        status = DirectoryStatus.loading;
        notifyListeners();
      }
      final local = await bind.mainGetMyId();
      final identity = await http
          .post(Uri.parse('$api/api/currentUser'),
              headers: {
                'Authorization': 'Bearer $token',
                'Content-Type': 'application/json'
              },
              body: jsonEncode({'id': local, 'uuid': await bind.mainGetUuid()}))
          .timeout(const Duration(seconds: 12));
      if (!current()) return;
      if (identity.statusCode != 200 ||
          jsonDecode(decode_http_response(identity))['name'] != account) {
        throw const FormatException();
      }
      final mine = <String, Peer>{};
      const size = 100;
      for (var page = 1; current(); page++) {
        final uri = Uri.parse('$api/api/peers').replace(queryParameters: {
          'current': '$page',
          'pageSize': '$size',
          'accessible': '',
          'status': '1'
        });
        final response = await http.get(uri, headers: {
          'Authorization': 'Bearer $token'
        }).timeout(const Duration(seconds: 12));
        if (!current()) return;
        final json = jsonDecode(decode_http_response(response));
        final denied = response.statusCode == 403 ||
            (json is Map &&
                '${json['error']}'.toLowerCase().contains('disabled'));
        if (denied && await bind.mainIsUsingPublicServer() && current()) {
          _devices = const [];
          status = DirectoryStatus.publicService;
          notifyListeners();
          return;
        }
        if (response.statusCode != 200) throw const FormatException();
        if (json is! Map ||
            json['error'] != null ||
            json['total'] is! int ||
            json['data'] is! List) throw const FormatException();
        final rows = json['data'] as List;
        for (final row in ownedRemoteRows(rows, account, local)) {
          final peer = PeerPayload.toPeer(PeerPayload.fromJson(row));
          mine[peer.id] = peer;
        }
        if (rows.isEmpty || page * size >= json['total']) break;
      }
      if (api != await bind.mainGetApiServer() || !current()) return;
      _devices = mine.values.toList()..sort((a, b) => a.id.compareTo(b.id));
      status = DirectoryStatus.ready;
    } catch (_) {
      if (!current()) return;
      _devices = const [];
      status = DirectoryStatus.unavailable;
    }
    notifyListeners();
  }

  @override
  void dispose() {
    _closed = true;
    _login?.dispose();
    _poll?.cancel();
    super.dispose();
  }
}
