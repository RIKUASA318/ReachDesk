/// Select only records assigned by the authenticated directory. Hostnames and
/// OS logins are display attributes, and local connection history has no owner.
Iterable<Map<String, dynamic>> ownedRemoteRows(
    List<dynamic> rows, String account, String localId) {
  if (account.isEmpty) return const [];
  return rows.whereType<Map<String, dynamic>>().where((row) {
    final id = row['id'];
    return row['user_name'] == account &&
        id is String &&
        id.isNotEmpty &&
        id != localId;
  });
}
