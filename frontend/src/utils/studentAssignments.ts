import type { StudentAssignment } from '../types/api'

/** Topshiriq hali yechim qabul qiladimi (e'lon qilingan va muddati o'tmagan). */
export function isActive(a: StudentAssignment, now = Date.now()) {
  return a.status === 'Published' && new Date(a.dueAtUtc).getTime() > now
}
