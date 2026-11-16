import { describe, expect, it } from 'vitest'
import type { MenuEntry } from '@app/types/session'
import { buildNav, buildSections, isTopNav } from './navTree'

const entry = (featureId: number, kind: MenuEntry['kind'], title: string, sortOrder: number, routePath: string | null = null, parentId: number | null = null): MenuEntry => ({
  featureId, parentId, title, kind, routePath, icon: kind === 1 ? 'Circle' : null, sortOrder, accessRight: 1,
})

/** The sidebar tree is built from the flat menu of the API. */
describe('buildNav', () => {
  it('keeps headers, top links and groups in menu order', () => {
    const nav = buildNav([
      entry(9, 1, 'Vicariate', 10, '/vicariates'),
      entry(7, 0, 'Church Profile', 8),
      entry(8, 1, 'Diocese', 9, '/diocese'),
      entry(1, 1, 'Dashboard', 1, '/'),
      entry(13, 1, 'Members', 14),
      entry(14, 2, 'Pastors Details', 15, '/priests', 13),
    ])
    expect(nav.map((node) => `${node.type}:${node.label}`)).toEqual(['link:Dashboard', 'header:Church Profile', 'link:Diocese', 'link:Vicariate', 'group:Members'])
    const group = nav.at(-1)
    expect(group?.type === 'group' ? group.children.map((child) => child.to) : []).toEqual(['/priests'])
  })

  it('drops a group without children and a header with nothing under it', () => {
    const nav = buildNav([
      entry(2, 0, 'Administration', 2),
      entry(4, 1, 'Communication', 5),
      entry(7, 0, 'Church Profile', 8),
      entry(8, 1, 'Diocese', 9, '/diocese'),
      entry(34, 0, 'Settings', 41),
    ])
    expect(nav.map((node) => node.label)).toEqual(['Church Profile', 'Diocese'])
  })

  it('gives an empty sidebar for an empty menu', () => {
    expect(buildNav([])).toEqual([])
  })
})

/** The top bar groups the tree by section header. */
describe('buildSections', () => {
  it('puts each link under its header, flattens groups, and keeps leading links in a section without a label', () => {
    const sections = buildSections(buildNav([
      entry(1, 1, 'Dashboard', 1, '/'),
      entry(7, 0, 'Church Profile', 8),
      entry(8, 1, 'Diocese', 9, '/diocese'),
      entry(13, 1, 'Members', 14),
      entry(14, 2, 'Pastors Details', 15, '/priests', 13),
      entry(20, 0, 'Reports', 20),
      entry(21, 1, 'Event Evaluations', 21, '/event-evaluations'),
    ]))
    expect(sections.map((section) => `${section.label}:${section.links.map((link) => link.to).join(',')}`)).toEqual([':/', 'Church Profile:/diocese,/priests', 'Reports:/event-evaluations'])
  })

  it('gives no section for an empty tree', () => {
    expect(buildSections([])).toEqual([])
  })
})

/** The layout setting picks the top bar only for 'top'. */
describe('isTopNav', () => {
  it('is true for top and false for side', () => {
    expect([isTopNav('top'), isTopNav('side')]).toEqual([true, false])
  })
})
