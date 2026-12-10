# EduCheck "docker" kod bajaruvchisi uchun sandbox image (Judge0 o'rniga, development uchun).
# Judge0 1.13 cgroup v1 talab qiladi; yangi Docker Desktop (WSL2) faqat cgroup v2 beradi. Bu image oddiy
# Docker konteynerida ishlaydi: tarmoqsiz, root'siz, faqat o'qiladigan fayl tizimi, CPU/xotira/jarayon limitlari bilan.
#
# Qurish (loyiha ildizidan, bir marta, ~5-10 daqiqa):
#   docker build -t educheck-runner:1 infrastructure/runner
# Tekshirish:
#   docker run --rm educheck-runner:1 educheck-selftest
FROM ubuntu:24.04

RUN apt-get update \
    && DEBIAN_FRONTEND=noninteractive apt-get install -y --no-install-recommends \
        python3 \
        g++ \
        openjdk-17-jdk-headless \
        nodejs \
        mono-mcs \
        fp-compiler \
        time coreutils \
    && rm -rf /var/lib/apt/lists/*

COPY educheck-run.sh /usr/local/bin/educheck-run
COPY educheck-selftest.sh /usr/local/bin/educheck-selftest
RUN sed -i 's/\r$//' /usr/local/bin/educheck-run /usr/local/bin/educheck-selftest \
    && chmod 0755 /usr/local/bin/educheck-run /usr/local/bin/educheck-selftest \
    && mkdir -p /box && chmod 1777 /box

ENV HOME=/tmp LANG=C.UTF-8 PYTHONDONTWRITEBYTECODE=1 PYTHONUNBUFFERED=1
USER 65534:65534
WORKDIR /box
