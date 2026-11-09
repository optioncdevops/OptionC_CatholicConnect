import { describe, expect, it } from 'vitest'
import type { MenuEntry } from '@app/types/session'
import { featureAccess } from './useFeatureAccess'

const menu: MenuEntry[] = [
  { featureId: 8, parentId: null, title: 'Diocese', kind: 1, routePath: '/diocese', icon: null, sortOrder: 9, accessRight: 2 },
  { featureId: 9, parentId: null, title: 'Vicariate', kind: 1, routePath: '/vicariates', icon: null, sortOrder: 10, accessRight: 1 },
]

/** The page access mirrors the right the API sent: Read/Write, Read Only or no access. */
describe('featureAccess', () => {
  it('lets a Read/Write role read and change', () => {
    expect(featureAccess(menu, '/vicariates')).toEqual({ canRead: true, canWrite: true })
  })

  it('lets a Read Only role read but not change', () => {
    expect(featureAccess(menu, '/diocese')).toEqual({ canRead: true, canWrite: false })
  })

  it('refuses a page outside the menu', () => {
    expect(featureAccess(menu, '/priests')).toEqual({ canRead: false, canWrite: false })
  })

  it('gives full access when the API sent no menu', () => {
    expect(featureAccess([], '/anything')).toEqual({ canRead: true, canWrite: true })
  })
})
