namespace NetScan.Services;

/// <summary>
/// One section of the NetScan user guide.
/// ParentId is empty for a top-level section. The Help tree collapses and expands these sections,
/// and the PDF writer prints them in the same order.
/// </summary>
public sealed class UserGuideSection
{
    public string Id { get; init; } = string.Empty;

    public string ParentId { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string Body { get; init; } = string.Empty;
}

/// <summary>
/// Full user-guide text for Help and for the downloadable PDF.
/// The wording is operational: what the control does, why the scan uses it, what you should see,
/// and what is useful or risky about the protocol itself. It does not describe how to attack a network.
/// </summary>
public static class UserGuideCatalog
{
    /// <summary>
    /// Returns every guide section in reading order.
    /// </summary>
    public static IReadOnlyList<UserGuideSection> GetSections()
    {
        return Sections;
    }

    private static readonly UserGuideSection[] Sections =
    {
        new()
        {
            Id = "how-to",
            Title = "How to run a scan",
            Body =
                "Use NetScan only on a network you are allowed to audit. A scan sends real packets. " +
                "That is normal for an inventory, and it is not something to point at a network you do not administer.\r\n\r\n" +
                "1. Open the Network Scan tab.\r\n" +
                "2. Choose the addresses. Leave Use IP Range unchecked when the target is one subnet: type the network address, such as 192.168.1.0, and pick the mask. " +
                "Check Use IP Range when the target is a start address through an end address that is not one mask. The box beside Use IP Range is the first address. End IP Address is the last address. Both ends are included.\r\n" +
                "3. Set Output Folder, or click Browse. CSV, Excel, and the running log of results are written there. The folder is created if it is missing.\r\n" +
                "4. Decide how much detail you need. Leave Deep Probe checked for a first audit so names and device types are filled in. Clear it when you only need to know which addresses answer and which common ports are open. The sections below explain every checkbox.\r\n" +
                "5. Click Start Scan. The bar and the list under the grid show progress. Results appear while the scan is still running. Click Cancel Scan to stop. Rows already found stay on screen.\r\n" +
                "6. Read the grid. Online, Total, and Visible are three different counts. Online means the address answered. Total is every address checked. Visible is what the Online Only filter is showing.\r\n" +
                "7. Click the IP address of a device that has open ports. The row opens and lists those ports. A web port can be opened in your browser. An SSH or Telnet port can be opened in PuTTY. An FTP port can be opened in an FTP session. You type any username and password yourself. NetScan does not store them and does not try them for you.\r\n" +
                "8. Click Export to Excel for a spreadsheet with every column, or Export to PDF for a printable table. Open, next to Browse, shows the files already written. Clear Results removes rows from the screen only. It does not delete saved files."
        },
        new()
        {
            Id = "addresses",
            Title = "Addresses you can scan",
            Body =
                "Every scan is a list of IPv4 addresses. An IPv4 address is four numbers from 0 to 255, such as 192.168.1.25. " +
                "NetScan can check one continuous subnet, or an explicit range, plus any extra addresses you add and minus any addresses you exclude.\r\n\r\n" +
                "Pick a target you are responsible for. Private addresses are the usual case: 10.0.0.0 through 10.255.255.255, 172.16.0.0 through 172.31.255.255, and 192.168.0.0 through 192.168.255.255. " +
                "Those ranges are used inside offices and homes. Addresses outside those ranges are public. Scanning public addresses, or a network that is not yours, is outside the purpose of this program.\r\n\r\n" +
                "Open the sections under this heading for the network address, the mask, a start-to-end range, and the include and exclude boxes."
        },
        new()
        {
            Id = "usable-ip",
            ParentId = "addresses",
            Title = "What a usable IP address is",
            Body =
                "Inside a subnet, not every address is meant for a computer. The mask decides two reserved addresses and a set of usable host addresses.\r\n\r\n" +
                "Take 192.168.1.0 with mask 255.255.255.0, which is the same as /24. The first address, 192.168.1.0, is the network address. It names the subnet. The last address, 192.168.1.255, is the broadcast address. A packet sent there is intended for every host in that subnet. The usable host addresses are 192.168.1.1 through 192.168.1.254. That is 254 addresses. One of them is usually the router, often .1 or .254. The rest are computers, phones, printers, cameras, and anything else that received an address from DHCP or was configured by hand.\r\n\r\n" +
                "A smaller mask leaves fewer hosts. /25 has 126 usable hosts. /26 has 62. /27 has 30. /28 has 14. The screen's mask list starts at /24 and goes through /28. If this computer's own network uses a different size, NetScan adds that size to the list when it reads the local adapter. The scanner itself can accept /12 through /32. A /12 is 1,048,576 addresses and is a poor first scan: use a range, or split the work with shards, unless you really mean to survey that much.\r\n\r\n" +
                "You type the network address, not a single host, when Use IP Range is off. 192.168.1.0 /24 means \"the whole subnet,\" not \"only the .0 address.\" NetScan still walks the host addresses in that block. Seeing .0 or .255 in a result is uncommon. They are checked because some poorly configured devices answer there, and a silent result on those two addresses is normal.\r\n\r\n" +
                "An address is \"usable\" for a device only when it is a host address in a subnet that is routed to that device, and when no other device is already using it. NetScan does not assign addresses and does not detect every conflict. If two devices answer for one address, the MAC address and the name can change between scans. Treat that as a conflict to investigate, not as two clean records.\r\n\r\n" +
                "What you should see: online rows with a MAC address when you scan from the same local network, because ARP works only on the local link. From another subnet you may still see ICMP or open ports, but the MAC column is often blank. That is a property of routing, not a failed scan.\r\n\r\n" +
                "How to improve the target: start with the subnet this computer is on. Confirm the address and mask printed by the adapter before you type a wider range. Exclude the scanner's own address if you do not want a row for this PC. Exclude a device your policy says must not be probed. Add a single server with Also include when it sits just outside the subnet you typed."
        },
        new()
        {
            Id = "subnet-mask",
            ParentId = "addresses",
            Title = "Subnet address and mask",
            Body =
                "Subnet / Network Address is the base address of the block. Subnet Mask / CIDR is the size of that block. Both are used only when Use IP Range is unchecked. When the range box is checked, these two controls are disabled so it is obvious they are not the target.\r\n\r\n" +
                "CIDR is a count of network bits. /24 means the first 24 bits stay fixed and the last 8 bits are the host. 24 bits of a 32-bit address is the familiar mask 255.255.255.0. /28 is 255.255.255.240 and holds 16 addresses, of which 14 are usable hosts.\r\n\r\n" +
                "Why it works this way: devices and routers decide \"on my subnet\" versus \"send to the gateway\" with this same mask. If you type 192.168.1.0 /24, you are asking for the same block a router would call LAN 1. If you type 192.168.1.20 /24, validation still treats the address as a member of 192.168.1.0/24 or rejects it when it is not the network address. Use the network address, the one that ends at a boundary for that mask.\r\n\r\n" +
                "What is useful: one mask matches how the network was built, so the report lines up with DHCP scopes and switch VLANs.\r\n\r\n" +
                "What goes wrong: a mask that is too big scans empty space and loads the network for a long time. A mask that is too small stops before the last real device. If the building uses 192.168.0.0/23, a /24 scan of 192.168.0.0 misses 192.168.1.0 through 192.168.1.255. Use the range boxes for a block the mask list does not express cleanly.\r\n\r\n" +
                "How to improve: read the adapter or the router before typing. Match one VLAN per scan when you can, so the MAC address column fills in and multicast name checks (mDNS, LLMNR, SSDP, WS-Discovery) can hear announcements."
        },
        new()
        {
            Id = "ip-range",
            ParentId = "addresses",
            Title = "Use IP Range",
            Body =
                "Use IP Range switches the target from \"one subnet\" to \"every address from A through B, including A and B.\" The start box is the one beside the checkbox. End IP Address is the last address.\r\n\r\n" +
                "Use it when the region is not a single mask the screen offers. 172.16.1.0 through 172.16.11.255 is eleven /24 blocks and is awkward as one CIDR. A range states it directly. Also use a range for a DHCP scope that is only .50 through .200 inside a larger subnet, so you do not probe the rest of the block.\r\n\r\n" +
                "The start must be numerically less than or equal to the end. Both must be four-part IPv4 addresses. The range can cross subnet boundaries. NetScan does not assume those addresses share a VLAN. ARP and multicast checks still only succeed for addresses on the same local link as this computer.\r\n\r\n" +
                "What is useful: you scan exactly the scope you were given, nothing wider.\r\n\r\n" +
                "What goes wrong: a reversed range, or a typo that spans a huge public block. Read the status line after you click Start Scan. It repeats the target. If the numbers are wrong, cancel immediately.\r\n\r\n" +
                "How to improve: for a multi-site range, set Shards so several computers divide the same start and end. Keep the seed and the other options the same on each computer if you need the pieces to fit back together."
        },
        new()
        {
            Id = "include-exclude",
            ParentId = "addresses",
            Title = "Also include and Exclude",
            Body =
                "Also include adds addresses that are outside the subnet or range. Exclude removes addresses that would otherwise be scanned. Separate entries with commas. Each box holds 511 characters. An entry can be a single address (10.1.1.5), a CIDR block (10.2.0.0/24), or a start-end range.\r\n\r\n" +
                "Exclude is a skip, not a softer scan. Those addresses are not probed. Use it for a medical device, a fragile controller, or this computer, when policy says not to touch it. Also include is how you add a server that lives on a neighboring subnet without widening the whole scan.\r\n\r\n" +
                "What is useful: the report matches the scope you were actually allowed to touch.\r\n\r\n" +
                "What goes wrong: a typo in Exclude can drop a subnet you meant to keep, and the grid will simply not show those devices. A typo in Also include can add a network you did not mean to probe. Read both boxes before Start Scan.\r\n\r\n" +
                "How to improve: keep the lists short and specific. Put the reason in your own notes outside the program if the list is a policy exception. The boxes are saved for the next launch."
        },
        new()
        {
            Id = "reports",
            Title = "Output folder and saved files",
            Body =
                "Output Folder is the directory that receives the scan files. Browse opens a folder picker. The default is C:\\Temp\\NetScan\\. The folder is created when it is missing.\r\n\r\n" +
                "During the scan, a line-oriented results file is written as devices are found, so a crash or a cancel still leaves what was already discovered. When the scan finishes, a CSV report is written. Export to Excel builds a workbook from the same rows with every column. Export to PDF builds a printable landscape table with the main columns: address, status, MAC, manufacturer, name, device type, open ports, and risk. Open, next to Browse, shows the directory in Explorer. Open Log File, at the right of the activity strip under the grid, opens the full NetScan.log; the strip itself shows only the latest three lines.\r\n\r\n" +
                "NetScan.log has a size limit, set by LogSizeLimitMB in NetScan.ini (10 MB unless you change it). NetScan never trims or deletes the log by itself. When the log passes the limit, NetScan asks you: save a copy somewhere you choose and then start fresh, delete everything and start fresh (after a second confirmation), or keep it for now. The question waits until a running scan finishes. If you keep the log, NetScan asks again after it grows by another quarter of the limit, or the next time NetScan starts.\r\n\r\n" +
                "Clear Results only clears the grid and the in-memory list. It does not delete files already written.\r\n\r\n" +
                "What is useful: you can hand the CSV or the workbook to someone who does not have NetScan installed.\r\n\r\n" +
                "What goes wrong: a folder you cannot write to stops the scan before it starts. A folder on a slow or full disk makes the final write fail even though the grid is full. The status line and the log under the grid say which one happened.\r\n\r\n" +
                "How to improve: use a local disk for the scan, then copy the finished file to a share. One folder per site or per date keeps audits from overwriting each other. The file name includes the date and time."
        },
        new()
        {
            Id = "results",
            Title = "Reading results and opening a device",
            Body =
                "Each grid row is one address. The IP address is the identity of the row. The other columns are evidence: did it answer ARP, did it answer ICMP, what name came back, which ports accepted a connection, and what Deep Probe added.\r\n\r\n" +
                "An address is online when something answered. That answer can be ARP, ICMP, a completed or refused TCP connection, or a Deep Probe response such as SNMP or a discovery announcement. A refused TCP connection still proves a host is there. A timeout does not.\r\n\r\n" +
                "Click the IP address on the left of a row that shows an arrow. The row expands and lists every port recorded as Open. Click one of those port rows to act on it. Web ports open in your browser. SSH and Telnet open in PuTTY when PuTTY is installed. FTP opens an FTP session. Other open ports are listed so you can see them; this screen does not start a remote desktop, a file share, or a mail session.\r\n\r\n" +
                "Click the same IP address again to collapse the list. Sorting the grid keeps your expanded rows with their address."
        },
        new()
        {
            Id = "online-only",
            ParentId = "results",
            Title = "Online Only",
            Body =
                "Online Only is a display filter. It does not change which addresses are scanned and it does not speed the scan up or slow it down.\r\n\r\n" +
                "On means the grid shows addresses that answered. Off means the grid also shows addresses that stayed quiet. The button text switches between Online Only: On and Online Only: Off. Total stays the full count. Visible changes with the filter. Online stays the count of addresses that answered.\r\n\r\n" +
                "Why you want it on: a /24 with ten devices is readable. Why you want it off: you are looking for gaps, such as a DHCP scope that should be full, or a server that should have answered and did not.\r\n\r\n" +
                "What goes wrong: leaving it on and concluding that an address does not exist. The address may have been scanned and may simply be quiet. Turn the filter off before you call an address unused.\r\n\r\n" +
                "How to improve: use On while you work through live devices and open their ports. Use Off when you reconcile the scan against a spreadsheet of expected addresses."
        },
        new()
        {
            Id = "open-web",
            ParentId = "results",
            Title = "Open a web page from a port",
            Body =
                "When an expanded port is a web service, the row says Open in browser. Click it. NetScan starts your default browser at that address and port.\r\n\r\n" +
                "Port 80 and the usual alternate HTTP ports use http://. Port 443 and alternate HTTPS ports, including 8443, use https://. Port 80 and port 443 omit the :port from the address because those are the defaults. 8443, 8080, and the other alternates keep the port, because the browser would otherwise use 80 or 443 and miss the service.\r\n\r\n" +
                "Why this is here: routers, printers, cameras, and controllers often serve a page, and the page title is the fastest way to see what is running. A title such as a router name or a printer model is the device telling you what it is. HTTP Inspection during the scan already records the title and the Server header when Deep Probe is on. Opening the browser lets you look at the page yourself.\r\n\r\n" +
                "If the page is a login, you type the username and password into the browser. NetScan never sees that password, does not store it, and does not try a default password. If you do not administer that device, stop at the login page.\r\n\r\n" +
                "What is useful: you confirm the device instead of trusting a guess from the port number alone. Port 80 being open only means some program accepted HTTP. The page tells you which program.\r\n\r\n" +
                "What is risky about the service, not about opening it: HTTP is not encrypted. On a shared network, anything on the path can read the page and a login typed into HTTP. A management page reachable from the whole LAN is an audit finding even when the password is strong. HTTPS encrypts the page. The browser may warn that the certificate is self-signed or that the name does not match. That warning is expected for a lot of internal devices. It means the certificate was not issued for a public name. Decide from your own knowledge of the device whether to continue. Prefer HTTPS when the device offers both.\r\n\r\n" +
                "How to improve: scan with HTTP Inspection and TLS Certificate turned on so the grid already shows the title and the certificate name before you open a browser. Use the browser when you need the actual page. Do not leave a management page open on a computer you are about to walk away from."
        },
        new()
        {
            Id = "open-session",
            ParentId = "results",
            Title = "Open SSH, Telnet, or FTP",
            Body =
                "SSH is TCP port 22. Telnet is TCP port 23. FTP is TCP port 21. Clicking the expanded row starts a session program and leaves the username and password to you.\r\n\r\n" +
                "SSH and Telnet use PuTTY when putty.exe is installed in Program Files or is on the PATH. NetScan starts PuTTY pointed at that address and port. PuTTY asks for the username and password. NetScan does not fill them in. If PuTTY is not installed, the scan still records that the port is open, and a message tells you that PuTTY was not found. Install PuTTY and click the port again.\r\n\r\n" +
                "FTP is not a protocol PuTTY speaks. For port 21, NetScan starts WinSCP when WinSCP is installed, otherwise it starts the Windows ftp program against that address. Either program asks you for the username and password. Nothing is tried automatically, including \"anonymous\" and including any default password.\r\n\r\n" +
                "Why you want the port in the scan: an open 22 means an administration shell is reachable, which is normal for switches, Linux servers, and some appliances, and worth knowing about. An open 23 means Telnet, which sends the password in the clear. An open 21 means FTP, which also sends the password in the clear unless the device is using a protected variant the banner would mention.\r\n\r\n" +
                "What is useful: from the inventory row you can sign in and confirm the device, using credentials you already hold.\r\n\r\n" +
                "What is risky about these services: Telnet and classic FTP expose the password to anything that can watch the traffic. SSH encrypts the session, which is why it replaced Telnet. An SSH port open to a network that should not administer the device is still a finding, because anyone who later learns the password can sign in. NetScan's port check only asks whether the port accepts a connection. The SSH banner, when Deep Probe collected one, is the server introducing itself. It is not a login.\r\n\r\n" +
                "How to improve the scan: leave banner collection on so the SSH column shows the software string. How a network owner reduces exposure: disable Telnet and FTP where SSH or a file copy over SSH can do the job, and limit the remaining administration ports to the admin network."
        },
        new()
        {
            Id = "deep-probe",
            Title = "Deep Probe",
            Body =
                "The first part of a scan answers a narrow question: did this address respond, and did these common TCP ports accept a connection? That is enough to know something is present. It is often not enough to know what it is. A row that only says 192.168.1.40 is online, with port 80 open, could be a router, a printer, a camera, or a test page on a PC.\r\n\r\n" +
                "Deep Probe is the set of extra questions NetScan asks after that. Each checkbox is one question. The questions use protocols that devices already speak for ordinary discovery and administration. NetScan does not log in, does not submit a password, and does not change a setting on the device.\r\n\r\n" +
                "The master checkbox is Deep Probe, at the start of the Identify card. When it is cleared, every box under it is ignored, even if those boxes stay checked, and the scan does less work. When it is checked, each sub-checkbox runs only if it is checked too. That is why you can keep Deep Probe on and turn off a single method that your network does not use.\r\n\r\n" +
                "Why you want it: names, web titles, certificate names, and SNMP descriptions are what make a report usable a month later. Why you might turn it off: a quick reachability check, a fragile network, or a scope that already has solid DNS and you only need open ports.\r\n\r\n" +
                "What it can do: fill Resolved Name, Name Source, Host Name, NetBIOS Name, HTTP Title, HTTP Server Header, SSH Banner, SNMP sysName, SNMP sysDescr, and SNMP sysObjectId. Device Type, Vendor, and Model are inferred from those strings and from the MAC manufacturer. They are conclusions from evidence, not a guarantee.\r\n\r\n" +
                "What it cannot do: see through a firewall that drops the protocol, hear multicast from another VLAN, or identify a device that answers nothing except a filtered ping.\r\n\r\n" +
                "How to improve results: run from a computer on the same subnet as the devices. ARP, mDNS, LLMNR, SSDP, and WS-Discovery are local-link methods. Reverse DNS depends on your DNS server, so it can work across subnets when the reverse zone is maintained. SNMP and HTTP depend on those ports being reachable from this computer. Read Name Source to see which method won. If the column is blank, that method did not answer; turning the checkbox off and on again will not invent a name the device did not send.\r\n\r\n" +
                "Each protocol section below covers how the check works, which port has to be open, why it is in the product, what you should see, what is useful, what is risky about the protocol, and how to get a better result."
        },
        new()
        {
            Id = "reverse-dns",
            ParentId = "deep-probe",
            Title = "Reverse DNS",
            Body =
                "Reverse DNS asks your DNS server which name belongs to an address. The record type is PTR. A forward lookup answers \"what address is fileserver.example.com?\" A reverse lookup answers \"what name is 192.168.1.25?\"\r\n\r\n" +
                "How it works: NetScan asks several name questions, not only the PTR. Reverse DNS asks your resolver which name belongs to the address. The same checkbox family also reads this computer's hosts file, which is how a browser finds names such as ai-server when nobody created a reverse record. When any method returns a short name (NetBIOS, SNMP sysName, hosts file, HTTP Location), NetScan does a forward lookup of that name using the same DNS search suffixes Windows already uses. If the A record points back at the scanned address, the FQDN is kept.\r\n\r\n" +
                "HTTP inspection is not limited to port 80. Every open TCP port that is not a known non-web service is asked GET /. If the reply is HTTP, Location and Title are read. A redirect to http://ai-server/login is enough to name the row. When a host name is known, NetScan sends the request again with Host: that name so a name-based virtual host can be distinguished from the IP default site. TLS certificate CN and SAN names are read on HTTPS ports.\r\n\r\n" +
                "Extra TCP ports are listed in C:\\Temp\\NetScan\\NetScan.ini as ExtraTcpPorts. Add appliance UI ports there (5004, 9000, and so on) without rebuilding. The built-in list still covers 21, 22, 23, 25, 53, 80, 135, 139, 443, 445, 554, 8080, 3389, and 8443.\r\n\r\n" +
                "What you should see: a real internal name such as printer-floor2.corp.example or ai-server, or a blank when no method answered. Blanks are common when the device never advertised a name and there is no PTR, no hosts-file row, and no HTTP redirect.\r\n\r\n" +
                "Why you want the check: it uses infrastructure you operate, and the name is the one your own DNS publishes. That is usually a better source than a name the device invented for itself.\r\n\r\n" +
                "What is useful: stable names for servers, printers, and anything that was registered on purpose.\r\n\r\n" +
                "What is risky: very little, compared with the other name checks. You are querying your resolver for data it already holds. The risk is accuracy, not exposure. A stale PTR points you at the wrong owner. A missing PTR looks like \"no name\" even when the device is important. DNS answers can be wrong if the resolver was compromised or if a lookup is forwarded to a resolver you do not trust. On a normal internal resolver, this check is the least controversial name source in the list.\r\n\r\n" +
                "How to improve the scan: if important devices have empty host names, add PTR records in the reverse zone and scan again. Do not expect this checkbox to name a phone or a guest laptop that never received a DNS record. Use NetBIOS, mDNS, or DHCP logs for those. How a network owner improves the data: treat reverse zones as part of the inventory, not as an optional extra."
        },
        new()
        {
            Id = "netbios",
            ParentId = "deep-probe",
            Title = "NetBIOS",
            Body =
                "NetBIOS is the older Windows naming system. A Windows computer can still answer with its computer name when another machine on the local network asks.\r\n\r\n" +
                "How it works: NetScan sends a NetBIOS node-status query to the address. The computer replies with the names it has registered. One of those names is the computer name. Others can mark a workgroup or a domain, and one can be the name of a user who is logged on. NetScan keeps the computer name in the NetBIOS Name column and can use it as the Resolved Name when DNS did not answer.\r\n\r\n" +
                "Ports that have to work: the name query uses UDP 137 on the target. If a firewall drops UDP 137, this checkbox returns nothing even when the computer is online. TCP 139 is the older NetBIOS session port and is in the port scan list. An open 139 means the computer still accepts that session service. TCP 445 is SMB, which carried the same file-sharing job forward. The name query does not need 139 or 445 to be open. Those ports are a separate fact, reported in their own columns.\r\n\r\n" +
                "What you should see: a short name, often in capitals, such as FRONTDESK or WKS-1042. A blank on a Windows PC usually means NetBIOS over TCP/IP was turned off, which is a common modern default, or UDP 137 never arrived.\r\n\r\n" +
                "Why you want the check: it still names a large number of Windows PCs that have no PTR record. For an inventory, that is often the difference between a usable row and a bare address.\r\n\r\n" +
                "What is useful: matching a row to a sticker on a PC or to a help-desk ticket without walking to the desk.\r\n\r\n" +
                "What is risky about the protocol: NetBIOS was designed for a LAN where every device was trusted. The reply is not authenticated. Any device that can send a packet to UDP 137 can ask for the name, and the answer can include the computer name and a logged-on name. That is information disclosure, not a break-in by itself. Separately, a hostile device already on the same LAN can sometimes answer name requests that were meant for a real computer, because the old name service does not prove who answered. NetScan only sends the query and reads the reply. It does not log in, and it does not impersonate a computer. Open TCP 139 or 445 is worth listing in an audit because file-sharing services are a common thing to review once you know they are reachable. Reachable does not mean they accept a blank password. This scan does not test passwords.\r\n\r\n" +
                "How to improve the scan: run it on the same subnet. If a current Windows image shows no NetBIOS name, leave the checkbox off for that site and rely on DNS. How a network owner reduces exposure: turn NetBIOS over TCP/IP off where DNS is complete, and do not expose 139 or 445 beyond the users who need file sharing."
        },
        new()
        {
            Id = "mdns",
            ParentId = "deep-probe",
            Title = "mDNS",
            Body =
                "mDNS is multicast DNS. Devices use it to announce a name on the local network without a DNS server. Apple calls the same idea Bonjour. You will see it on printers, phones, TVs, speakers, cameras, and some building devices. The names often end in .local.\r\n\r\n" +
                "How it works: the device sends, or answers, a DNS-shaped message to the multicast address 224.0.0.251 on UDP 5353. Every device on that local link can hear it. NetScan listens and may ask for the name that belongs to the address. The name it learns is stored with Name Source mDNS when that source is the one kept.\r\n\r\n" +
                "Ports that have to work: UDP 5353, multicast, on the same local network. There is no connection to open on the device. A router that does not forward multicast, which is the normal case, means you will not hear mDNS for a device on another VLAN. A Wi-Fi network that isolates clients also blocks it.\r\n\r\n" +
                "What you should see: a friendly name such as Front-Desk-Printer.local or a phone name the user chose. You may also see a model string inside the discovery notes when the announcement included one.\r\n\r\n" +
                "Why you want the check: these devices often have no PTR record and no NetBIOS name. mDNS is the only name they will ever volunteer.\r\n\r\n" +
                "What is useful: finding printers and media devices that nobody registered in an inventory.\r\n\r\n" +
                "What is risky about the protocol: announcements are not authenticated. A device on the same LAN can claim a .local name. That matters if some other program trusts .local names to decide where to send a job or a login. The information in the announcement is also public to the whole local network by design, including model and sometimes services. NetScan reading the announcement does not make that worse. The finding, if there is one, is that a device is advertising itself on a network where you did not expect it.\r\n\r\n" +
                "How to improve the scan: sit on the same VLAN as the devices, on a wired port if Wi-Fi isolation is on. If the site has no devices that use Bonjour, the checkbox adds wait time and little data, and you can clear it. How a network owner reduces unwanted exposure: use client isolation on guest Wi-Fi so guests cannot see each other's announcements, and do not rely on .local names for anything that requires a trusted identity."
        },
        new()
        {
            Id = "llmnr",
            ParentId = "deep-probe",
            Title = "LLMNR",
            Body =
                "LLMNR is Link-Local Multicast Name Resolution. Windows uses it when a DNS lookup fails. The computer asks the local network, by multicast, who owns a short name. Other Windows computers answer for their own names.\r\n\r\n" +
                "How it works: the query and the answer use UDP 5355 and the multicast address 224.0.0.252. Like mDNS, this stays on the local link. NetScan uses it as another way to learn the name of a Windows host that did not have a PTR record. When the name is kept, Name Source can show LLMNR.\r\n\r\n" +
                "Ports that have to work: UDP 5355 must not be blocked between this computer and the target, and both must be on the same local network. There is no TCP port to look at in the grid for LLMNR itself.\r\n\r\n" +
                "What you should see: a Windows host name. If DNS already answered, you may never see LLMNR as the Name Source, because a real DNS answer is preferred. A blank is normal on networks where LLMNR has been disabled by policy.\r\n\r\n" +
                "Why you want the check: it recovers names on older or lightly managed Windows networks where reverse DNS was never maintained.\r\n\r\n" +
                "What is useful: fewer anonymous Windows rows in the report.\r\n\r\n" +
                "What is risky about the protocol: LLMNR, like NetBIOS name service, does not prove that the answer came from the real owner of the name. A device that is already on the same LAN can answer a name query and receive traffic that was meant for someone else. That is a known property of the protocol, and it is the reason many organizations turn LLMNR off. NetScan's check is a name query used to label an address you are already auditing. It is not a login and it is not a way to redirect someone else's traffic. If your report shows LLMNR names and your standard build was supposed to disable LLMNR, the finding is that the disable did not reach those computers.\r\n\r\n" +
                "How to improve the scan: prefer Reverse DNS when the reverse zone is good, and leave LLMNR on only where Windows names would otherwise be blank. How a network owner reduces exposure: disable LLMNR by policy once DNS is reliable, and confirm with a scan that Name Source no longer comes back as LLMNR."
        },
        new()
        {
            Id = "snmp",
            ParentId = "deep-probe",
            Title = "SNMP",
            Body =
                "SNMP is the Simple Network Management Protocol. Switches, routers, printers, UPS units, and a lot of appliances answer a small set of standard questions: system name, system description, and a vendor object id. Those three strings are often the best identification in the whole scan.\r\n\r\n" +
                "How it works: NetScan sends a read request to UDP 161 on the device. The request uses the community string \"public\", which is the factory read-only community on a great many devices. The device replies with sysName, sysDescr, and sysObjectId when that community is accepted. Those land in the SNMP columns. A sysDescr might say the vendor, the model, and the software version in one line. The object id is a dotted number that vendors assign to a product family.\r\n\r\n" +
                "Ports that have to work: UDP 161 on the target, from this computer. SNMP is not multicast, so it can work across a router when nothing filters UDP 161. Many sites do filter it, and then the columns stay blank even though the device is online. TCP port checks do not tell you whether UDP 161 is open. A response in the SNMP columns is the evidence.\r\n\r\n" +
                "What you should see: a system name that matches the hostname the operator configured, and a description that includes a model. If the community is not \"public\", you see a blank. That blank often means the device was configured more carefully, not that SNMP is absent.\r\n\r\n" +
                "Why you want the check: infrastructure devices are hard to identify from a port list. SNMP was built to answer \"what are you?\" and the answer is usually specific.\r\n\r\n" +
                "What is useful: model and firmware clues you can match to a vendor advisory list later, by reading the description yourself.\r\n\r\n" +
                "What is risky about the protocol: SNMPv1 and SNMPv2c, which is what a community string means, do not encrypt the request or the reply, and the community is the only secret. \"public\" is not a secret. Anyone who can send a UDP packet to port 161 and who knows that community can read the same fields NetScan reads, and on a badly configured device a read-write community would allow changes. NetScan sends a read. It does not send a set, and it does not try other community strings. Finding that \"public\" still answers is itself an audit result: the device is willing to describe itself to anyone on the network who asks. The safer setups are SNMPv3 with a real user, or UDP 161 reachable only from a management station.\r\n\r\n" +
                "How to improve the scan: run it from a host that is allowed to reach UDP 161. If your devices use a community other than \"public\", this checkbox will stay blank on purpose; do not expect NetScan to guess communities. How a network owner reduces exposure: retire the \"public\" community, prefer SNMPv3, and limit which addresses can reach UDP 161. After that change, a clean audit shows online devices with empty SNMP columns, and the names come from DNS instead."
        },
        new()
        {
            Id = "ssdp",
            ParentId = "deep-probe",
            Title = "SSDP",
            Body =
                "SSDP is the Simple Service Discovery Protocol, the discovery half of UPnP. Televisions, game consoles, media players, some printers, and some consumer routers announce themselves on the local network so other devices can find them.\r\n\r\n" +
                "How it works: announcements and searches use UDP 1900 and the multicast address 239.255.255.250. The message is a short HTTP-like text that names the device type and often a URL where a longer description lives. NetScan records what the announcement says. It uses that to name or classify the device when the text is specific enough.\r\n\r\n" +
                "Ports that have to work: UDP 1900 multicast on the same local link. As with mDNS, another VLAN is silent unless a router is set up to relay this multicast, which most are not. The description URL, if you open it later, is an ordinary web port on the device and will also show up in the port list when that port is one of the ports being scanned.\r\n\r\n" +
                "What you should see: a device type such as a media renderer, a gateway, or a printer, sometimes with a model. Discovery notes carry the extra text when there is no cleaner column for it.\r\n\r\n" +
                "Why you want the check: consumer and AV devices rarely have DNS records. SSDP is how they introduce themselves.\r\n\r\n" +
                "What is useful: an unexpected gateway or TV on a network that was supposed to be only PCs and printers.\r\n\r\n" +
                "What is risky about the protocol: SSDP trusts the local network. The announcement is not authenticated, so a device can claim to be a kind of product it is not. Some home routers also expose UPnP control that can add port forwards. That behavior is in the router, not in this scan. NetScan does not send a port-forward command and does not call UPnP actions. The audit point is simply that the device is advertising, and if the advertisement is a gateway, its management page deserves a look under your normal admin process.\r\n\r\n" +
                "How to improve the scan: be on the same LAN segment as the TVs and printers. Clear the checkbox on a locked-down server VLAN where multicast discovery is dropped and only wastes timeout time. How a network owner reduces exposure: disable UPnP on routers that do not need it, and keep guest networks from seeing SSDP on the office LAN."
        },
        new()
        {
            Id = "wsdiscovery",
            ParentId = "deep-probe",
            Title = "WS-Discovery",
            Body =
                "WS-Discovery is a web-services discovery protocol. Windows systems and many network printers use it to announce that they exist and what kind of device they are. It is the mechanism behind some of the icons that appear automatically in Windows when a printer is powered on.\r\n\r\n" +
                "How it works: probes and announcements are SOAP messages sent by UDP to port 3702, multicast address 239.255.255.250. The message identifies the device and the types it implements. NetScan reads that identification and can use it as a name or a device type.\r\n\r\n" +
                "Ports that have to work: UDP 3702 on the local link. It does not cross a normal router. A host firewall that drops multicast UDP leaves the column blank.\r\n\r\n" +
                "What you should see: a printer or a Windows computer describing its type, sometimes with a friendly name that matches the name in Devices and Printers.\r\n\r\n" +
                "Why you want the check: printers are the devices people most often forget to put in an inventory, and WS-Discovery is a direct statement of \"I am a printer\" that a port scan only implies.\r\n\r\n" +
                "What is useful: separating printers from PCs that merely have a high port open.\r\n\r\n" +
                "What is risky about the protocol: the announcement is not authenticated. On a local network, a device can announce a false type. The practical audit issue is smaller than with name services that applications trust for logins: a fake printer announcement is mostly a nuisance. The information disclosed is the same information Windows already displays to every user on that LAN. NetScan does not enroll the device or send a print job.\r\n\r\n" +
                "How to improve the scan: run it on the printer VLAN, or on the user VLAN if that is where the printers sit. If printers are identified well enough by SNMP, you can clear this box to shorten the scan. How a network owner reduces noise: leave WS-Discovery enabled on printers that users must find, and block multicast discovery from networks that should not see those printers."
        },
        new()
        {
            Id = "http",
            ParentId = "deep-probe",
            Title = "HTTP Inspection",
            Body =
                "HTTP Inspection connects to the device's web port, reads the first response, and stores the page title and the Server header. It does not submit a form, does not follow a login, and does not send a password.\r\n\r\n" +
                "How it works: for an address with a web port open, NetScan opens a short TCP connection, sends a normal page request, and reads the headers and the start of the page. The HTML title element becomes HTTP Title. The Server header, when the device sends one, becomes HTTP Server Header. A title is often more honest than a port number: \"HP LaserJet\", \"Router Login\", or the name of a building controller.\r\n\r\n" +
                "Ports that have to work: every open TCP port that is not a known non-web service (SSH, SMB, RDP, and similar) is asked GET /. Extra ports from ExtraTcpPorts in the INI are included. A filtered port produces no title. HTTPS ports are also handled by the TLS check, which reads the certificate rather than the page, because the page is encrypted.\r\n\r\n" +
                "What you should see: a short title and sometimes a server string such as a printer firmware name or a small embedded web server. Empty fields mean the port did not serve HTTP, the page had no title, or the device closed the connection.\r\n\r\n" +
                "Why you want the check: it is the quickest way to tell a router from a printer from a camera without opening a browser on every row.\r\n\r\n" +
                "What is useful: the title goes into the spreadsheet, so the review can happen away from the live network.\r\n\r\n" +
                "What is risky about the service: HTTP does not encrypt. The title NetScan reads is the same title anyone on the path could read. A login page on HTTP means the password, when someone types it, can also be read on that path. The finding to record is \"management page is on HTTP,\" not a copy of anyone's password. NetScan does not attempt a login, including factory logins. Opening the page later from the expanded port row uses your browser, and any password you type stays in that browser.\r\n\r\n" +
                "How to improve the scan: keep this checkbox on whenever Deep Probe is on. It is cheap compared with the value of the title. If titles are blank but port 80 is open, the device may be speaking HTTPS only, or it may need a specific host name. Use the expanded row and look in the browser. How a network owner reduces exposure: move management pages to HTTPS, and do not leave them reachable from every VLAN."
        },
        new()
        {
            Id = "tls",
            ParentId = "deep-probe",
            Title = "TLS certificate",
            Body =
                "The TLS certificate check reads the name on the device's certificate. It does not sign in, and it does not accept the certificate on your behalf.\r\n\r\n" +
                "How it works: NetScan starts a TLS handshake on the HTTPS port far enough to receive the certificate, then closes the connection. The certificate's subject name, and sometimes a subject alternative name, is a hostname the administrator typed when the certificate was created. That name is stored and can become the Resolved Name when DNS had nothing. The handshake does not send a username or a password.\r\n\r\n" +
                "Ports that have to work: TCP 443 is the usual HTTPS port in the scan. TCP 8443 is included so the alternate management port used by many routers, controllers, and appliances is checked too. If the port is filtered, there is no certificate to read.\r\n\r\n" +
                "What you should see: an internal hostname, sometimes a model name the vendor put in the certificate, or a blank when the port is not TLS. You will not see a browser-style \"trusted\" or \"not trusted\" judgment in the grid. Trust is a decision about who issued the certificate and whether the name matches the address you typed.\r\n\r\n" +
                "Why you want the check: appliances often have a certificate and no DNS record. The certificate name is the name the installer chose.\r\n\r\n" +
                "What is useful: you can search the report for a hostname even when reverse DNS is empty.\r\n\r\n" +
                "What is risky about the service: the certificate is public by design. Anyone who can connect to the port can read the same name. A self-signed certificate, an expired certificate, or a name that does not match the address is common on internal devices and is a maintenance signal, not proof of a break-in. It becomes a serious problem only if people are trained to click past the browser warning on sites that should have a real certificate. When you open 443 or 8443 from the expanded row, the browser shows that warning itself. Continue only when you know this is your device.\r\n\r\n" +
                "How to improve the scan: keep the checkbox on. A certificate name plus an HTTP title is enough to identify most appliances. How a network owner improves the devices: issue internal certificates with the real hostname, and stop using 8443 as an forgotten extra admin port."
        },
        new()
        {
            Id = "speed",
            Title = "Speed, order, and load",
            Body =
                "A scan is many small checks: an ARP request, an ICMP echo, a TCP connection or a SYN, and the Deep Probe queries. The controls in this group decide how fast those checks are allowed to leave this computer and how they are ordered.\r\n\r\n" +
                "Faster is not automatically better. A switch, a Wi-Fi access point, or a small firewall will drop packets when the burst is too high, and the report then shows timeouts for devices that are actually online. Slower is not automatically kinder in a useful way either: a scan that runs for hours is harder to compare with the network's real state.\r\n\r\n" +
                "The defaults are a global cap of 4000 probes per second, 800 probes per second inside any one /24, 64 addresses in flight, and 1 retry after a timeout. Those numbers are a starting point for a local gigabit LAN. A VPN, a Wi-Fi link, or a WAN site usually wants lower rates and the same or slightly higher retries.\r\n\r\n" +
                "Change one thing at a time. If devices you can ping by hand show up as timed out, lower the per-/24 rate before you raise retries. If the scan is idle and the network is local, raise in-flight hosts before you raise the global cap."
        },
        new()
        {
            Id = "randomize",
            ParentId = "speed",
            Title = "Randomize order",
            Body =
                "Randomize order checks addresses in a mixed order instead of .1, then .2, then .3.\r\n\r\n" +
                "Why it works this way: a straight count hits one switch or one Wi-Fi cell with a tight series of neighbors. Mixing the order spreads that load, so a single segment is less likely to drop packets and look empty. The set of addresses does not change. Only the sequence changes.\r\n\r\n" +
                "What you should see: the progress lines jump around the range instead of climbing. The final report is the same set of devices.\r\n\r\n" +
                "What is useful: fewer false timeouts on busy local networks.\r\n\r\n" +
                "What goes wrong: two scans are harder to watch side by side while they run, because the rows do not fill from the bottom of the range upward. Clear the checkbox when you want numeric order for a demonstration or for a capture you are comparing packet by packet.\r\n\r\n" +
                "How to improve: leave it on for real audits. Set Seed to a number you write down when you need a later scan to use the same mixed order. Seed 0 chooses a new order every run."
        },
        new()
        {
            Id = "syn",
            ParentId = "speed",
            Title = "Raw SYN (Administrator)",
            Body =
                "A normal port check completes a TCP connection: it sends SYN, receives SYN-ACK, sends ACK, then closes. The target's log, if it has one, records a completed connection that immediately ended. That is honest and works without special privileges.\r\n\r\n" +
                "Raw SYN sends the SYN and judges the port from the reply without completing the handshake. A SYN-ACK means open. A reset means closed. Silence means filtered or unreachable. This needs a raw socket, which Windows allows when the program is running as Administrator. The checkbox label says so. If you are not an administrator, leave it off. The normal connect check still runs.\r\n\r\n" +
                "Why you might turn it on: it is faster and it leaves fewer completed connections in application logs. Why you might leave it off: some firewalls and some intrusion logs treat a SYN that never completes as more suspicious than a connection that opens and closes, and you cannot use it from a standard user account. Results can also differ on a middlebox that only passes a fully completed handshake.\r\n\r\n" +
                "What you should see: the same Open, Closed, or timed-out states in the port columns. The method is different. The meaning of Open is still \"this port accepted the start of a TCP connection.\" Neither method logs in.\r\n\r\n" +
                "What is useful: a large port sweep finishes sooner on a LAN you administer, from an elevated console.\r\n\r\n" +
                "What is risky: incomplete handshakes are noisier in some security monitors. On a network with an operations team, tell them before you enable it so the monitor does not page someone. The check does not grant access to the service behind the port.\r\n\r\n" +
                "How to improve: use the normal connect mode unless you have a reason to go faster and you are already running elevated. If SYN mode marks a port filtered and connect mode marks it open, trust connect mode for that device and leave SYN off for the rest of that site."
        },
        new()
        {
            Id = "global-rate",
            ParentId = "speed",
            Title = "Global probes per second",
            Body =
                "Global probes/sec is the ceiling for the whole scan, across every address. A probe is one check, not one device. One address can cost several probes: ICMP, a handful of TCP ports, and Deep Probe queries.\r\n\r\n" +
                "The default is 4000. The control allows 10 through 20000. A laptop on Wi-Fi will not usefully send 20000 probes per second, and the access point will drop the excess. The report then under-counts live devices.\r\n\r\n" +
                "Why the cap exists: it protects this computer, the switch it is plugged into, and every WAN link between here and the target. Without a cap, in-flight hosts and a fast CPU will send as fast as the stack allows.\r\n\r\n" +
                "What is useful: a predictable load you can explain to a network operator before you start.\r\n\r\n" +
                "What goes wrong: raising it because the scan feels slow, then discovering the slowness was a remote site with a 10 megabit link. The extra speed becomes packet loss.\r\n\r\n" +
                "How to improve: on a local gigabit LAN, the default is reasonable. Across a WAN, start near the low hundreds and move up only while timeouts stay rare. Watch the progress text. A scan that reports a high rate and a high timeout count is going too fast, not too slow."
        },
        new()
        {
            Id = "per24-rate",
            ParentId = "speed",
            Title = "Per /24 probes per second",
            Body =
                "Per /24 probes/sec is a second ceiling, applied inside each block of 256 addresses. The global cap can still be high, while any single /24 is held to this number. The default is 800. The control allows 5 through 20000.\r\n\r\n" +
                "Why it exists: a large range contains many /24 blocks. A global rate of 4000 pointed at one /24 for the first part of the scan would hit that one LAN at 4000. The per-/24 cap spreads the attention so one subnet is not the entire load.\r\n\r\n" +
                "What you should see: a long range moves through several subnets instead of exhausting the first subnet at the maximum global rate.\r\n\r\n" +
                "What is useful: scanning a building-wide range without burying the first VLAN.\r\n\r\n" +
                "What goes wrong: setting this equal to the global cap removes the protection. Setting it very low makes a single-/24 scan take much longer than the global number suggests, because the per-/24 cap is the one that binds.\r\n\r\n" +
                "How to improve: keep it below the global cap. For a single /24 on a healthy LAN, 800 is a sane default. For a /24 that is mostly Wi-Fi, try a few hundred."
        },
        new()
        {
            Id = "inflight",
            ParentId = "speed",
            Title = "In-flight hosts",
            Body =
                "In-flight hosts is how many addresses are being checked at the same time. The default is 64. The control allows 1 through 256.\r\n\r\n" +
                "This is concurrency, not a packet rate. Sixty-four addresses in flight, each waiting on a timeout, can sit quietly. The rate caps still limit how fast new probes are started. If timeouts are long and in-flight is small, the scan spends most of its time waiting. If in-flight is large and the rate caps are high, you are back to a burst.\r\n\r\n" +
                "What is useful: overlap the wait. While one address is slow to refuse a port, other addresses make progress.\r\n\r\n" +
                "What goes wrong: a small router with a small connection table can fill up when too many TCP handshakes are outstanding. The symptom is random timeouts that disappear when you drop in-flight to 16 or 32.\r\n\r\n" +
                "How to improve: raise in-flight first when a local scan is limited by waiting, not by packet loss. Lower it when a firewall or a WAN accelerator is in the path. Leave the rate caps in place either way."
        },
        new()
        {
            Id = "retries",
            ParentId = "speed",
            Title = "Timeout retries",
            Body =
                "Timeout retries is how many extra attempts a check gets after it times out. The default is 1, so a check is tried, and if it times out it is tried once more. The control allows 0 through 3. An answer, including \"closed,\" is not retried. Only silence is retried.\r\n\r\n" +
                "Why it exists: Wi-Fi, busy switches, and rate limiting drop single packets. One retry catches a device that missed the first probe. It does not turn a powered-off device into an online device.\r\n\r\n" +
                "What you should see: fewer one-off gaps on a network you know is busy. The scan takes longer in proportion to how many checks time out.\r\n\r\n" +
                "What goes wrong: setting it to 3 on a wide range multiplies the time spent on empty address space, which is most of a typical subnet. You wait four times on thousands of addresses where nobody lives.\r\n\r\n" +
                "How to improve: use 0 when you need a fast map and you will rescan the gaps. Use 1 for a normal audit. Use 2 on a lossy link after you have already lowered the rate. Do not use retries as a substitute for a rate the network can actually carry."
        },
        new()
        {
            Id = "seed",
            ParentId = "speed",
            Title = "Seed",
            Body =
                "Seed is the number that picks the mixed order when Randomize order is checked. 0 means \"choose a new order for this run.\" Any other number repeats the same order whenever the target list is the same.\r\n\r\n" +
                "Why it exists: a later scan can walk the addresses in the same sequence, which matters when you are comparing two captures or when several computers split the work with shards. The seed does not change which addresses are included. Exclude, include, the range, and the mask do that.\r\n\r\n" +
                "What you should see: with 0, a second scan of the same subnet does not visit the first address first again. With a fixed seed, it does follow the same sequence.\r\n\r\n" +
                "What is useful: reproducibility. Write the seed into your notes next to the scan id when you care.\r\n\r\n" +
                "What goes wrong: expecting a fixed seed to produce the same order after you edited Exclude or the range. The order is of the list that remains. Change the list and the sequence of remaining addresses changes even with the same seed.\r\n\r\n" +
                "How to improve: leave 0 for everyday scans. Set a shared nonzero seed on every computer that is scanning a shard of the same target."
        },
        new()
        {
            Id = "shards",
            Title = "Splitting a large scan",
            Body =
                "Shards divide one target list across several computers. Shards is how many pieces. Shard index is which piece this computer scans. The first piece is 0. A single computer doing the whole target uses Shards 1 and Shard index 0, which is the default.\r\n\r\n" +
                "Example: four computers, Shards 4 on every computer, Shard index 0 on the first, 1 on the second, 2 on the third, and 3 on the fourth. Each computer must be given the same subnet or the same start and end, the same include and exclude text, and the same seed if Randomize order is on. They then hold four parts of one survey. You combine the CSV files afterward.\r\n\r\n" +
                "The index cannot be greater than or equal to the count. The control enforces that. Index 4 with Shards 4 is not a valid fifth piece; the valid indexes are 0, 1, 2, and 3.\r\n\r\n" +
                "Why it exists: one computer has one link. Four computers on four different points in the building finish a wide survey sooner and keep each local LAN's ARP and multicast checks working for the devices near that computer.\r\n\r\n" +
                "What goes wrong: different include lists, or one computer left on Shards 1, so it scans everything while the others also scan their pieces. You then have duplicates, which the report will show as the same address found more than once. Match the settings before you start.\r\n\r\n" +
                "How to improve: for a normal one-office scan, do not touch these controls. Use them only when the address count or the travel time justifies a second computer. Keep a note of which index each computer ran."
        }
    };
}
