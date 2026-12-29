"""Counting what each address or identity has done lately."""
import collections
import ipaddress
import time


class Window:
    """At most `limit` events a key within `seconds`."""

    def __init__(self, limit, seconds, keys=10000, clock=time.monotonic):
        self.limit, self.seconds, self.keys, self.clock = limit, seconds, keys, clock
        self.events = {}

    def over(self, key):
        times = self.events.get(key)
        if times is None:
            return False
        while times and self.clock() - times[0] > self.seconds:
            times.popleft()
        if not times:
            del self.events[key]
        return len(times) >= self.limit

    def add(self, key):
        # Bounded, so someone with many addresses can't grow this without end.
        if key not in self.events and len(self.events) >= self.keys:
            del self.events[next(iter(self.events))]
        self.events.setdefault(key, collections.deque(maxlen=self.limit)).append(self.clock())

    def take(self, key):
        """Counts an event, or returns False if the key has had its share."""
        if self.over(key):
            return False
        self.add(key)
        return True

    def forget(self, key):
        self.events.pop(key, None)


def source(address):
    """Who to count against: one IPv4 address, or an IPv6 /64, which is what one customer is given."""
    try:
        ip = ipaddress.ip_address(address)
    except ValueError:
        return address
    ip = getattr(ip, "ipv4_mapped", None) or ip
    return str(ip) if ip.version == 4 else str(ipaddress.ip_network(f"{ip}/64", strict=False))
