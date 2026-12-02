import type { QueryClient } from '@tanstack/react-query'

/**
 * Cache invalidation that reaches other modules' queries. A module never imports another module (rule F-19), so the query key roots that
 * several modules read live here, by name, and the module that changes the data calls one of these helpers next to its own invalidation.
 * This file exists only in this app (it is not part of the byte-identical shared set of rule F-15).
 */

/** The query key roots of the lookup lists that more than one module reads. */
const SUPPORT_LOOKUP_KEYS = [
  ['lookups'],
  ['dioceses', 'options'],
  ['parishes', 'options'],
  ['congregations', 'countries'],
  ['congregations', 'states'],
  ['user-rights', 'roles'],
] as const

/** The query key roots of the diocese, parish and congregation option lists (selects and filters) of every module. */
const SCOPE_LIST_KEYS = [
  ['dioceses', 'options'],
  ['parishes', 'options'],
  ['congregations', 'options'],
  ['user-rights', 'dioceses'],
  ['user-rights', 'parishes'],
] as const

const invalidateAll = (client: QueryClient, keys: readonly (readonly string[])[]): Promise<void[]> =>
  Promise.all(keys.map((queryKey) => client.invalidateQueries({ queryKey })))

/** The query key roots of the Acutis role lists that other modules read: the Role select of User Details and the Role select of User Rights. */
const ROLE_LIST_KEYS = [['users', 'roles'], ['user-rights', 'roles']] as const

/** A role changed in Role Details: the role selects of User Details and User Rights are read again. */
export const invalidateRoleLists = (client: QueryClient): Promise<void[]> => invalidateAll(client, ROLE_LIST_KEYS)

/** A country, state or role changed in Data Acquisition: every module's copy of those lookup lists is read again. */
export const invalidateSupportLookups = (client: QueryClient): Promise<void[]> => invalidateAll(client, SUPPORT_LOOKUP_KEYS)

/** A diocese, a parish or a congregation was created, updated or deleted: every module's option lists are read again. */
export const invalidateScopeLists = (client: QueryClient): Promise<void[]> => invalidateAll(client, SCOPE_LIST_KEYS)
