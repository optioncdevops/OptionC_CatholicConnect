import type { ReactNode } from 'react'
import { Bell, BookOpen, Church, Cross, ClipboardList, Columns3, FileText, Filter, GraduationCap, History, Image, Info, KeyRound, MapPin, Megaphone, NotebookPen, Send, Settings, Users } from '@app/components/icons/fontAwesome'

/** The first word that matches decides; the section title is only read, so a page that passes its own `icon` is never changed. */
const RULES: readonly (readonly [RegExp, ReactNode])[] = [
  [/access|security|account|password/i, <KeyRound key="k" className="size-6" aria-hidden />],
  [/address|contact|location/i, <MapPin key="m" className="size-6" aria-hidden />],
  [/baptism|eucharist|confirmation|holy orders|ordination|anointing/i, <Cross key="x" className="size-6" aria-hidden />],
  [/sacrament/i, <Church key="c" className="size-6" aria-hidden />],
  [/education/i, <GraduationCap key="g" className="size-6" aria-hidden />],
  [/formation/i, <BookOpen key="b" className="size-6" aria-hidden />],
  [/history|landmark/i, <History key="h" className="size-6" aria-hidden />],
  [/note|remark|proceeding|agenda|objective|vision|description|content|message/i, <NotebookPen key="n" className="size-6" aria-hidden />],
  [/photo|image|picture|attachment|banner/i, <Image key="i" className="size-6" aria-hidden />],
  [/filter/i, <Filter key="f" className="size-6" aria-hidden />],
  [/column/i, <Columns3 key="cl" className="size-6" aria-hidden />],
  [/send|recipient/i, <Send key="s" className="size-6" aria-hidden />],
  [/notification/i, <Bell key="bl" className="size-6" aria-hidden />],
  [/announce/i, <Megaphone key="mg" className="size-6" aria-hidden />],
  [/participant|people|user|member/i, <Users key="u" className="size-6" aria-hidden />],
  [/action|template|setting|prefix|calendar/i, <Settings key="st" className="size-6" aria-hidden />],
  [/activit|program|item/i, <ClipboardList key="cp" className="size-6" aria-hidden />],
]

/** The icon of a form section that did not choose one, from its title: every section of every form page then has an icon, as Diocese Details does. */
export function defaultSectionIcon(title: string): ReactNode {
  const hit = RULES.find(([pattern]) => pattern.test(title))
  return hit ? hit[1] : (/information|detail|general|basic/i.test(title) ? <Info className="size-6" aria-hidden /> : <FileText className="size-6" aria-hidden />)
}
