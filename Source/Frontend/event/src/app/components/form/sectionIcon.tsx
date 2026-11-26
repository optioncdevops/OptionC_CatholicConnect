import type { ReactNode } from 'react'
import { CalendarDays, ClipboardList, Coins, FileText, Image, Info, KeyRound, MapPin, MessageSquare, Settings, Share2, Ticket, Users, Video } from '@app/components/icons/fontAwesome'

/** The first rule that matches the section title decides; a page that passes its own `icon` is never changed. */
const RULES: readonly (readonly [RegExp, ReactNode])[] = [
  [/account|password|sign in|verification|security/i, <KeyRound key="key" className="size-6" aria-hidden />],
  [/address|location|where/i, <MapPin key="map" className="size-6" aria-hidden />],
  [/schedule|start and end|sales period|validity|date/i, <CalendarDays key="cal" className="size-6" aria-hidden />],
  [/money|budget|donation|totals|offer|discount|fund/i, <Coins key="coin" className="size-6" aria-hidden />],
  [/greeting|invitation|message/i, <MessageSquare key="msg" className="size-6" aria-hidden />],
  [/photo|image|picture|logo|cover|background/i, <Image key="img" className="size-6" aria-hidden />],
  [/live stream/i, <Video key="vid" className="size-6" aria-hidden />],
  [/social/i, <Share2 key="share" className="size-6" aria-hidden />],
  [/ticket/i, <Ticket key="tk" className="size-6" aria-hidden />],
  [/question|survey|registration|form/i, <ClipboardList key="cl" className="size-6" aria-hidden />],
  [/contact|personal|user|speaker|sponsor|attendee|people|participant|organization/i, <Users key="us" className="size-6" aria-hidden />],
  [/setting|badge|template/i, <Settings key="set" className="size-6" aria-hidden />],
]

/** The icon of a form section that did not choose one, from its title, so every section of every form page has an icon. */
export function defaultSectionIcon(title: string): ReactNode {
  const hit = RULES.find(([pattern]) => pattern.test(title))
  return hit ? hit[1] : (/information|detail|general|basic/i.test(title) ? <Info className="size-6" aria-hidden /> : <FileText className="size-6" aria-hidden />)
}
