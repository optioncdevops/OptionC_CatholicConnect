import { describe, expect, it } from 'vitest'
import { INITIAL_TABLE_STATE } from '@app/components/dataTable'
import type { MenuEntry } from '@app/types/session'
import { PROGRAM_NODE_ID, SUPPORT_NODES, toInput, toSupportDataQuery, toUpdateInput, visibleNodes } from './dataAcquisitionUtils'

const entry = (routePath: string): MenuEntry => ({ featureId: 1, parentId: null, title: routePath, kind: 1, routePath, icon: null, sortOrder: 1, accessRight: 1 })

describe('visibleNodes', () => {
  it('shows every node when the menu is empty (prototype mode)', () => {
    expect(visibleNodes([]).map((node) => node.id)).toEqual([1, 2, 3, 4, 5, 6, 7])
  })

  it('hides Song Category and the Blogs & Forums nodes when the menu has none of their entries', () => {
    expect(visibleNodes([entry('/data-acquisition')]).map((node) => node.id)).toEqual([2, 3, 4, 5])
  })

  it('shows the Blogs & Forums nodes with the Forums entry alone and Song Category with Song Library', () => {
    expect(visibleNodes([entry('/forums'), entry('/song-library')]).map((node) => node.id)).toEqual([1, 2, 3, 4, 5, 6, 7])
  })
})

describe('toSupportDataQuery', () => {
  it('sends the study level filter for the Program list only', () => {
    expect(toSupportDataQuery(PROGRAM_NODE_ID, INITIAL_TABLE_STATE, '3').studyLevelId).toBe(3)
    expect(toSupportDataQuery(3, INITIAL_TABLE_STATE, '3').studyLevelId).toBeUndefined()
  })

  it('maps the table state to one-based paging and leaves an empty search out', () => {
    const query = toSupportDataQuery(1, { ...INITIAL_TABLE_STATE, pageIndex: 2, search: '' }, null)
    expect(query).toMatchObject({ supportDataId: 1, pageNumber: 3, search: undefined, studyLevelId: undefined })
  })
})

describe('toInput and toUpdateInput', () => {
  it('trims the name and sends the study level for a program only', () => {
    expect(toInput(PROGRAM_NODE_ID, { name: ' Grade 1 ', studyLevelId: '2' })).toEqual({ supportDataId: 4, name: 'Grade 1', studyLevelId: 2 })
    expect(toInput(5, { name: ' Teacher ', studyLevelId: '2' })).toEqual({ supportDataId: 5, name: 'Teacher' })
  })

  it('adds the id of the row to an update', () => {
    expect(toUpdateInput(2, 9, { name: 'Catechist', studyLevelId: '' })).toEqual({ supportDataId: 2, name: 'Catechist', id: 9 })
  })

  it('declares the seven nodes in the legacy order', () => {
    expect(SUPPORT_NODES.map((node) => node.label)).toEqual(['Song Category', 'User Role', 'Study Level', 'Program', 'Occupation', 'Blogs & Forums Category', 'Blogs & Forums Tag'])
  })
})
